using FluentAssertions;
using Moq;
using SIMS.Application.Common;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Tests;

public class RegistrationAndGradeTests
{
    [Fact]
    [Trait("TestCase", "TC06")]
    public async Task RegisterAsync_ValidStudentAndAvailableSection_ReturnsSuccess()
    {
        var student = new Student { Id = 1, StudentCode = "ST-1" };
        var section = Section(10, 4, 2);
        var uow = RegistrationUnitOfWork(student, section);
        uow.Enrollments.Setup(repository => repository.IsRegisteredAsync(1, 4, "2026-1")).ReturnsAsync(false);
        uow.Enrollments.Setup(repository => repository.GetRegisteredCountAsync(10)).ReturnsAsync(0);
        uow.Enrollments.Setup(repository => repository.GetByStudentAndClassSectionAsync(1, 10))
            .ReturnsAsync((Enrollment?)null);
        uow.UnitOfWork.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);

        var result = await new StudentRegistrationFacade(uow.UnitOfWork.Object).RegisterAsync(1, 10);

        result.Succeeded.Should().BeTrue();
        uow.Enrollments.Verify(repository => repository.AddAsync(It.Is<Enrollment>(e =>
            e.StudentId == 1 && e.ClassSectionId == 10 && e.Status == EnrollmentStatus.Registered)), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC06")]
    public async Task RegisterAsync_DuplicateEnrollment_ReturnsFailure()
    {
        var uow = RegistrationUnitOfWork(new Student { Id = 1 }, Section(10, 4, 2));
        uow.Enrollments.Setup(repository => repository.IsRegisteredAsync(1, 4, "2026-1")).ReturnsAsync(true);

        var result = await new StudentRegistrationFacade(uow.UnitOfWork.Object).RegisterAsync(1, 10);

        result.Succeeded.Should().BeFalse();
        uow.Enrollments.Verify(repository => repository.AddAsync(It.IsAny<Enrollment>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC07")]
    public async Task RegisterAsync_FullClass_ReturnsFailure()
    {
        var section = Section(10, 4, 1);
        section.Enrollments.Add(new Enrollment { StudentId = 99, Status = EnrollmentStatus.Registered });
        var uow = RegistrationUnitOfWork(new Student { Id = 1 }, section);
        uow.Enrollments.Setup(repository => repository.IsRegisteredAsync(1, 4, "2026-1")).ReturnsAsync(false);
        uow.Enrollments.Setup(repository => repository.GetRegisteredCountAsync(10)).ReturnsAsync(1);

        var result = await new StudentRegistrationFacade(uow.UnitOfWork.Object).RegisterAsync(1, 10);

        result.Succeeded.Should().BeFalse();
        uow.Enrollments.Verify(repository => repository.AddAsync(It.IsAny<Enrollment>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC07")]
    public async Task CancelAsync_RegisteredUngradedEnrollment_ReturnsSuccess()
    {
        var enrollment = new Enrollment { Id = 5, StudentId = 1, Status = EnrollmentStatus.Registered };
        var uow = new Mock<IUnitOfWork>();
        var enrollments = new Mock<IEnrollmentRepository>();
        var grades = new Mock<IGradeRepository>();
        enrollments.Setup(repository => repository.GetByIdAsync(5)).ReturnsAsync(enrollment);
        grades.Setup(repository => repository.GetByEnrollmentAsync(5)).ReturnsAsync((Grade?)null);
        uow.SetupGet(work => work.Enrollments).Returns(enrollments.Object);
        uow.SetupGet(work => work.Grades).Returns(grades.Object);
        uow.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);

        var result = await new StudentRegistrationFacade(uow.Object).CancelAsync(5, 1);

        result.Succeeded.Should().BeTrue();
        enrollment.Status.Should().Be(EnrollmentStatus.Cancelled);
        enrollments.Verify(repository => repository.Update(enrollment), Times.Once);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(-1, false)]
    [InlineData(10.5, false)]
    [Trait("TestCase", "TC08")]
    public async Task SaveGradesAsync_ScoreBoundary_IsAcceptedOnlyWhenWithinRange(double score, bool expectedSuccess)
    {
        var enrollment = new Enrollment { Id = 5, StudentId = 1, Student = new Student { StudentCode = "ST-1", FullName = "Student" } };
        var section = Section(10, 4, 10);
        section.FacultyId = 2;
        section.Enrollments.Add(enrollment);
        var uow = new Mock<IUnitOfWork>();
        var sections = new Mock<IClassSectionRepository>();
        var grades = new Mock<IGradeRepository>();
        sections.Setup(repository => repository.GetByIdAsync(10)).ReturnsAsync(section);
        var enrollments = new Mock<IEnrollmentRepository>();
        enrollments.Setup(repository => repository.GetForGradeUpdateAsync(
                10, It.IsAny<IReadOnlyCollection<int>>()))
            .ReturnsAsync(new[] { enrollment });
        uow.SetupGet(work => work.ClassSections).Returns(sections.Object);
        uow.SetupGet(work => work.Enrollments).Returns(enrollments.Object);
        uow.SetupGet(work => work.Grades).Returns(grades.Object);
        uow.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);

        var result = await new GradeService(uow.Object).SaveGradesAsync(2, 10, new[]
        {
            new UpdateGradeDto { EnrollmentId = 5, ProcessScore = score, MidtermScore = score, FinalScore = score }
        });

        result.Succeeded.Should().Be(expectedSuccess);
    }

    [Fact]
    [Trait("TestCase", "TC09")]
    public async Task GetClassGradesAsync_FacultyFromAnotherSection_ReturnsFailure()
    {
        var section = Section(10, 4, 10);
        section.FacultyId = 7;
        var uow = new Mock<IUnitOfWork>();
        var sections = new Mock<IClassSectionRepository>();
        sections.Setup(repository => repository.GetWithRegisteredEnrollmentsAsync(10)).ReturnsAsync(section);
        uow.SetupGet(work => work.ClassSections).Returns(sections.Object);

        var result = await new GradeService(uow.Object).GetClassGradesAsync(8, 10);

        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    [Trait("TestCase", "TC09")]
    public void GradeCalculator_TotalAndCpa_ReturnExpectedValues()
    {
        GradeCalculator.CalculateTotal(0, 10, 10).Should().Be(8);
        GradeCalculator.CalculateTotal(10, 10, 10).Should().Be(10);
        GradeCalculator.ToScale4(10).Should().Be(4);
        GradeCalculator.CalculateCpa(new[] { (4.0, 3), (2.0, 2) }).Should().Be(3.2);
    }

    private static ClassSection Section(int id, int courseId, int capacity) => new()
    {
        Id = id, CourseId = courseId, Semester = "2026-1", MaxStudents = capacity,
        Course = new Course { Id = courseId, CourseCode = "CS101", Name = "Course", Credits = 3 }
    };

    private static (Mock<IUnitOfWork> UnitOfWork, Mock<IEnrollmentRepository> Enrollments) RegistrationUnitOfWork(Student student, ClassSection section)
    {
        var uow = new Mock<IUnitOfWork>();
        var students = new Mock<IStudentRepository>();
        var sections = new Mock<IClassSectionRepository>();
        var enrollments = new Mock<IEnrollmentRepository>();
        students.Setup(repository => repository.GetByIdAsync(student.Id)).ReturnsAsync(student);
        sections.Setup(repository => repository.GetByIdAsync(section.Id)).ReturnsAsync(section);
        enrollments.Setup(repository => repository.GetRegisteredCountAsync(section.Id))
            .ReturnsAsync(section.Enrollments.Count(e => e.Status == EnrollmentStatus.Registered));
        enrollments.Setup(repository => repository.GetByStudentAndClassSectionAsync(student.Id, section.Id))
            .ReturnsAsync((Enrollment?)null);
        uow.SetupGet(work => work.Students).Returns(students.Object);
        uow.SetupGet(work => work.ClassSections).Returns(sections.Object);
        uow.SetupGet(work => work.Enrollments).Returns(enrollments.Object);
        return (uow, enrollments);
    }
}
