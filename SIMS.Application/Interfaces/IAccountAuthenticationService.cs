using SIMS.Application.Common;

namespace SIMS.Application.Interfaces;

public interface IAccountAuthenticationService
{
    Task<AccountSignInResult> SignInAsync(string email, string password, bool rememberMe);
    Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
    Task SignOutAsync();
}

public sealed record AccountSignInResult(bool Succeeded, bool MustChangePassword);
