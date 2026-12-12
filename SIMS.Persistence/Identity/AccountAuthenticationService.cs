using Microsoft.AspNetCore.Identity;
using SIMS.Application.Common;
using SIMS.Application.Interfaces;

namespace SIMS.Persistence.Identity;

public sealed class AccountAuthenticationService : IAccountAuthenticationService
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;

    public AccountAuthenticationService(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager)
    {
        _signInManager = signInManager;
        _userManager = userManager;
    }

    public async Task<AccountSignInResult> SignInAsync(string email, string password, bool rememberMe)
    {
        var result = await _signInManager.PasswordSignInAsync(
            email, password, rememberMe, lockoutOnFailure: false);
        if (!result.Succeeded)
            return new AccountSignInResult(false, false);

        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
            return new AccountSignInResult(true, false);

        return new AccountSignInResult(true, user.MustChangePassword);
    }

    public async Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
            return Result.Fail("The account could not be found.");

        user.MustChangePassword = false;
        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
        {
            user.MustChangePassword = true;
            return Result.Fail(string.Join("; ", result.Errors.Select(error => error.Description)));
        }

        await _signInManager.RefreshSignInAsync(user);
        return Result.Success();
    }

    public Task SignOutAsync() => _signInManager.SignOutAsync();
}
