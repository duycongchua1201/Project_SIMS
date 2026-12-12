using SIMS.Application.Common;
using SIMS.Application.Interfaces;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Application.Services;

public class StudentRegistrationFacade : IStudentRegistrationFacade
{
    private readonly IUnitOfWork _uow;

    public StudentRegistrationFacade(IUnitOfWork uow) => _uow = uow;

    public async Task<Result> RegisterAsync(int studentId, int classSectionId)
    {
        var student = await _uow.Students.GetByIdAsync(studentId);
        if (student is null || student.IsDeleted)
            return Result.Fail("Student not found.");

        var section = await _uow.ClassSections.GetByIdAsync(classSectionId);
        if (section is null)
            return Result.Fail("Class section not found.");

        if (await _uow.Enrollments.IsRegisteredAsync(studentId, section.CourseId, section.Semester))
            return Result.Fail("You are already enrolled in this course for the selected semester.");

        var registeredCount = await _uow.Enrollments.GetRegisteredCountAsync(classSectionId);
        if (registeredCount >= section.MaxStudents)
            return Result.Fail("This class section is full.");

        var old = await _uow.Enrollments.GetByStudentAndClassSectionAsync(studentId, classSectionId);
        if (old is not null)
        {
            old.Status = EnrollmentStatus.Registered;
            old.EnrolledAt = DateTime.UtcNow;
            _uow.Enrollments.Update(old);
        }
        else
        {
            await _uow.Enrollments.AddAsync(new Enrollment
            {
                StudentId = studentId,
                ClassSectionId = classSectionId,
                EnrolledAt = DateTime.UtcNow,
                Status = EnrollmentStatus.Registered
            });
        }

        await _uow.SaveChangesAsync();
        return Result.Success();
    }

    public async Task<Result> CancelAsync(int enrollmentId, int studentId)
    {
        var enrollment = await _uow.Enrollments.GetByIdAsync(enrollmentId);
        if (enrollment is null || enrollment.StudentId != studentId)
            return Result.Fail("Enrollment not found.");

        if (enrollment.Status != EnrollmentStatus.Registered)
            return Result.Fail("This enrollment is no longer active.");

        var grade = await _uow.Grades.GetByEnrollmentAsync(enrollmentId);
        if (grade?.TotalScore10 != null)
            return Result.Fail("This course has a recorded grade, so the enrollment cannot be cancelled.");

        enrollment.Status = EnrollmentStatus.Cancelled;
        _uow.Enrollments.Update(enrollment);
        await _uow.SaveChangesAsync();
        return Result.Success();
    }
}
