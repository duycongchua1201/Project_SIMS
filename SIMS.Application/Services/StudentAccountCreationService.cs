using System.Security.Cryptography;
using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public sealed class StudentAccountCreationService : IStudentAccountCreationService
{
    private const string Uppercase = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lowercase = "abcdefghijkmnopqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@$%*-_?";
    private const string AllCharacters = Uppercase + Lowercase + Digits + Symbols;

    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityService _identityService;
    private readonly IStudentService _studentService;

    public StudentAccountCreationService(
        IUnitOfWork unitOfWork,
        IIdentityService identityService,
        IStudentService studentService)
    {
        _unitOfWork = unitOfWork;
        _identityService = identityService;
        _studentService = studentService;
    }

    public async Task<Result<CreatedStudentAccountDto>> CreateAsync(CreateStudentDto student)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync();
        var temporaryPassword = GenerateTemporaryPassword();
        var identityResult = await _identityService.CreateUserAsync(
            student.Email.Trim(), temporaryPassword, "Student", mustChangePassword: true);

        if (!identityResult.Succeeded || string.IsNullOrWhiteSpace(identityResult.Data))
        {
            await transaction.RollbackAsync();
            return Result<CreatedStudentAccountDto>.Fail(
                identityResult.Error ?? "The student account could not be created.");
        }

        var studentResult = await _studentService.CreateAsync(student, identityResult.Data);
        if (!studentResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return Result<CreatedStudentAccountDto>.Fail(studentResult.Error ?? "The student record could not be created.");
        }

        await transaction.CommitAsync();
        return Result<CreatedStudentAccountDto>.Success(
            new CreatedStudentAccountDto(student.Email.Trim(), temporaryPassword));
    }

    private static string GenerateTemporaryPassword()
    {
        var characters = new char[20];
        characters[0] = RandomCharacter(Uppercase);
        characters[1] = RandomCharacter(Lowercase);
        characters[2] = RandomCharacter(Digits);
        characters[3] = RandomCharacter(Symbols);

        for (var index = 4; index < characters.Length; index++)
            characters[index] = RandomCharacter(AllCharacters);

        for (var index = characters.Length - 1; index > 0; index--)
        {
            var otherIndex = RandomNumberGenerator.GetInt32(index + 1);
            (characters[index], characters[otherIndex]) = (characters[otherIndex], characters[index]);
        }

        return new string(characters);
    }

    private static char RandomCharacter(string characters) =>
        characters[RandomNumberGenerator.GetInt32(characters.Length)];
}
