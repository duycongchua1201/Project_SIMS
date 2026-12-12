using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class GradeService : IGradeService
{
    private readonly IUnitOfWork _uow;

    public GradeService(IUnitOfWork uow) => _uow = uow;

    public async Task<Result<List<GradeEntryDto>>> GetClassGradesAsync(int facultyId, int classSectionId)
    {
        var section = await _uow.ClassSections.GetWithRegisteredEnrollmentsAsync(classSectionId);
        if (section is null)
            return Result<List<GradeEntryDto>>.Fail("Class section not found.");
        if (section.FacultyId != facultyId)
            return Result<List<GradeEntryDto>>.Fail("You are not assigned to this class section.");

        var list = section.Enrollments
            .Select(e => new GradeEntryDto
            {
                EnrollmentId = e.Id,
                StudentCode = e.Student.StudentCode,
                StudentName = e.Student.FullName,
                ProcessScore = e.Grade?.ProcessScore,
                MidtermScore = e.Grade?.MidtermScore,
                FinalScore = e.Grade?.FinalScore,
                TotalScore10 = e.Grade?.TotalScore10,
                Score4 = e.Grade?.Score4,
                LetterGrade = e.Grade?.TotalScore10 is double t ? GradeCalculator.ToLetter(t) : null
            })
            .OrderBy(g => g.StudentCode)
            .ToList();

        return Result<List<GradeEntryDto>>.Success(list);
    }

    public async Task<Result> SaveGradesAsync(int facultyId, int classSectionId, IEnumerable<UpdateGradeDto> grades)
    {
        var inputs = grades.ToList();

        // Validate scores are within the 0-10 range.
        foreach (var g in inputs)
        {
            if (!IsValid(g.ProcessScore) || !IsValid(g.MidtermScore) || !IsValid(g.FinalScore))
                return Result.Fail("Scores must be between 0 and 10.");
        }

        var section = await _uow.ClassSections.GetByIdAsync(classSectionId);
        if (section is null) return Result.Fail("Class section not found.");
        if (section.FacultyId != facultyId) return Result.Fail("You are not assigned to this class section.");

        var enrollments = await _uow.Enrollments.GetForGradeUpdateAsync(
            classSectionId, inputs.Select(input => input.EnrollmentId).Distinct().ToArray());
        var enrollmentsById = enrollments.ToDictionary(enrollment => enrollment.Id);

        foreach (var input in inputs)
        {
            if (!enrollmentsById.TryGetValue(input.EnrollmentId, out var enrollment))
                return Result.Fail("A student is not enrolled in this class section.");

            var grade = enrollment.Grade;
            var isNew = grade is null;
            grade ??= new Grade { EnrollmentId = enrollment.Id };

            grade.ProcessScore = input.ProcessScore;
            grade.MidtermScore = input.MidtermScore;
            grade.FinalScore = input.FinalScore;
            grade.TotalScore10 = GradeCalculator.CalculateTotal(input.ProcessScore, input.MidtermScore, input.FinalScore);
            grade.Score4 = grade.TotalScore10.HasValue ? GradeCalculator.ToScale4(grade.TotalScore10.Value) : null;

            if (isNew) await _uow.Grades.AddAsync(grade);
            else _uow.Grades.Update(grade);
        }

        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    private static bool IsValid(double? score) => score is null or (>= 0 and <= 10);
}
