using SIMS.Application.Common;

namespace SIMS.Application.Interfaces;

public interface IIdentityService
{
    Task<Result<string>> CreateUserAsync(string email, string password, string role, bool mustChangePassword);
    Task<Result<string>> CreateUserAsync(string email, string password, string role);
    Task<Result<string>> EnsureUserAndPasswordAsync(
        string email, string password, string role, bool mustChangePassword);
    Task<Result> DeleteUserAsync(string userId);
}