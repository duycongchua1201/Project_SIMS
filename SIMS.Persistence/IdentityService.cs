using Microsoft.AspNetCore.Identity;
using SIMS.Application.Common;
using SIMS.Application.Interfaces;

namespace SIMS.Persistence.Identity;

public class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;

    public IdentityService(UserManager<ApplicationUser> userManager) => _userManager = userManager;

    public Task<Result<string>> CreateUserAsync(string email, string password, string role) =>
        CreateUserAsync(email, password, role, mustChangePassword: false);

    public async Task<Result<string>> CreateUserAsync(
        string email, string password, string role, bool mustChangePassword)
    {
        var existing = await _userManager.FindByEmailAsync(email);
        if (existing is not null)
            return Result<string>.Fail("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            MustChangePassword = mustChangePassword
        };
        var created = await _userManager.CreateAsync(user, password);
        if (!created.Succeeded)
            return Result<string>.Fail(string.Join("; ", created.Errors.Select(e => e.Description)));

        var added = await _userManager.AddToRoleAsync(user, role);
        if (!added.Succeeded)
        {
            var deleted = await _userManager.DeleteAsync(user);
            var message = string.Join("; ", added.Errors.Select(e => e.Description));
            if (!deleted.Succeeded)
                message = $"{message}; account cleanup failed: {string.Join("; ", deleted.Errors.Select(e => e.Description))}";
            return Result<string>.Fail(message);
        }

        return Result<string>.Success(user.Id);
    }

    public async Task<Result<string>> EnsureUserAndPasswordAsync(
        string email, string password, string role, bool mustChangePassword)
    {
        var user = await _userManager.FindByEmailAsync(email);
        if (user is null)
            return await CreateUserAsync(email, password, role, mustChangePassword);

        if (!await _userManager.IsInRoleAsync(user, role))
        {
            var roleResult = await _userManager.AddToRoleAsync(user, role);
            if (!roleResult.Succeeded)
                return Result<string>.Fail(string.Join("; ", roleResult.Errors.Select(e => e.Description)));
        }

        // Existing accounts may be used by real users. Seeding must never reset
        // their password or alter account state such as MustChangePassword.
        return Result<string>.Success(user.Id);
    }

    public async Task<Result> DeleteUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null) return Result.Success();
        var r = await _userManager.DeleteAsync(user);
        return r.Succeeded ? Result.Success()
                           : Result.Fail(string.Join("; ", r.Errors.Select(e => e.Description)));
    }
}
