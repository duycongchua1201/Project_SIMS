using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SIMS.Application.Interfaces;

namespace SIMS.Persistence.Seeding;

public sealed class IdentitySeeder
{
    private const string AdminRole = "Administrator";
    private const string FacultyRole = "Faculty";
    private const string StudentRole = "Student";

    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IIdentityService _identityService;
    private readonly DemoSeedOptions _options;

    public IdentitySeeder(
        RoleManager<IdentityRole> roleManager,
        IIdentityService identityService,
        IOptions<DemoSeedOptions> options)
    {
        _roleManager = roleManager;
        _identityService = identityService;
        _options = options.Value;
    }

    public async Task<IReadOnlyDictionary<string, string>> SeedAsync(bool includeDemoUsers)
    {
        foreach (var roleName in new[] { AdminRole, FacultyRole, StudentRole })
        {
            if (await _roleManager.RoleExistsAsync(roleName))
                continue;

            var result = await _roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    $"Could not create role '{roleName}': {FormatErrors(result.Errors)}");
        }

        if (!includeDemoUsers)
            return new Dictionary<string, string>();

        var adminPassword = RequirePassword(_options.Admin.Password, "DemoSeed:Admin:Password");
        var facultyPassword = RequirePassword(_options.Faculty.Password, "DemoSeed:Faculty:Password");
        var studentPassword = RequirePassword(_options.Student.Password, "DemoSeed:Student:Password");

        var users = new (string Email, string Password, string Role)[]
        {
            ("admin@sims.com", adminPassword, AdminRole),
            ("faculty@sims.com", facultyPassword, FacultyRole),
            ("gv002@sims.com", facultyPassword, FacultyRole),
            ("student@sims.com", studentPassword, StudentRole),
            ("se11111@sims.com", studentPassword, StudentRole),
            ("se22222@sims.com", studentPassword, StudentRole),
            ("se33333@sims.com", studentPassword, StudentRole),
            ("se44444@sims.com", studentPassword, StudentRole),
            ("ba55555@sims.com", studentPassword, StudentRole),
            ("ba66666@sims.com", studentPassword, StudentRole),
            ("ba77777@sims.com", studentPassword, StudentRole),
            ("ba88888@sims.com", studentPassword, StudentRole),
            ("ba99999@sims.com", studentPassword, StudentRole)
        };

        var userIds = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (email, password, role) in users)
        {
            var result = await _identityService.EnsureUserAndPasswordAsync(
                email, password, role, mustChangePassword: false);
            if (!result.Succeeded || string.IsNullOrWhiteSpace(result.Data))
                throw new InvalidOperationException(
                    $"Could not seed demo identity '{email}': {result.Error ?? "No user ID was returned."}");

            userIds.Add(email, result.Data);
        }

        return userIds;
    }

    private static string RequirePassword(string? password, string settingName)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException(
                $"Demo seed password configuration '{settingName}' is required in Development.");

        return password;
    }

    private static string FormatErrors(IEnumerable<IdentityError> errors) =>
        string.Join("; ", errors.Select(error => error.Description));
}
