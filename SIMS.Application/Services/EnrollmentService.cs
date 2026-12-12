using SIMS.Application.DTOs;
using SIMS.Application.Interfaces;
using SIMS.Application.Mappings;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class EnrollmentService : IEnrollmentService
{
    private readonly IUnitOfWork _uow;

    public EnrollmentService(IUnitOfWork uow) => _uow = uow;

    public async Task<IEnumerable<ClassSectionDto>> GetClassesForStudentAsync(int studentId, string? semester = null)
    {
        var classes = await _uow.ClassSections.GetAllWithDetailsAsync(semester);
        var registeredIds = await _uow.Enrollments.GetRegisteredClassSectionIdsAsync(studentId);

        return classes
            .OrderBy(c => c.Semester).ThenBy(c => c.Course.CourseCode)
            .Select(c => c.ToDto(isRegistered: registeredIds.Contains(c.Id)));
    }

    public Task<IReadOnlyList<string>> GetSemestersAsync() =>
        _uow.ClassSections.GetSemestersAsync();

    public async Task<IEnumerable<EnrollmentDto>> GetMyEnrollmentsAsync(int studentId) =>
        (await _uow.Enrollments.GetActiveByStudentAsync(studentId))
            .Select(e => e.ToDto());

}