using FluentAssertions;
using Moq;
using SIMS.Application.DTOs;
using SIMS.Application.Services;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;

namespace SIMS.Tests;

public class StudentAndCourseServiceTests
{
    [Fact]
    [Trait("TestCase", "TC03")]
    public async Task CreateAsync_ValidStudent_ReturnsSuccessAndPersistsStudent()
    {
        var students = new Mock<IStudentRepository>();
        students.Setup(repository => repository.StudentCodeExistsAsync("ST-001")).ReturnsAsync(false);
        var unitOfWork = CreateUnitOfWork(students: students);
        unitOfWork.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);
        Student? added = null;
        students.Setup(repository => repository.AddAsync(It.IsAny<Student>()))
            .Callback<Student>(student => added = student)
            .Returns(Task.CompletedTask);

        var result = await new StudentService(unitOfWork.Object).CreateAsync(StudentDto("ST-001"), "user-1");

        result.Succeeded.Should().BeTrue();
        added.Should().NotBeNull();
        added!.StudentCode.Should().Be("ST-001");
        added.UserId.Should().Be("user-1");
        unitOfWork.Verify(work => work.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC04")]
    public async Task CreateAsync_DuplicateStudentId_ReturnsFailureWithoutPersisting()
    {
        var students = new Mock<IStudentRepository>();
        students.Setup(repository => repository.StudentCodeExistsAsync("ST-001")).ReturnsAsync(true);
        var unitOfWork = CreateUnitOfWork(students: students);

        var result = await new StudentService(unitOfWork.Object).CreateAsync(StudentDto("ST-001"), "user-1");

        result.Succeeded.Should().BeFalse();
        students.Verify(repository => repository.AddAsync(It.IsAny<Student>()), Times.Never);
        unitOfWork.Verify(work => work.SaveChangesAsync(), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC05")]
    public async Task UpdateAsync_ExistingCourse_ReturnsSuccessAndUpdatesCourse()
    {
        var course = new Course { Id = 7, CourseCode = "CS101", Name = "Old", Credits = 3 };
        var courses = new Mock<ICourseRepository>();
        courses.Setup(repository => repository.GetByIdAsync(7)).ReturnsAsync(course);
        var unitOfWork = CreateUnitOfWork(courses: courses);
        unitOfWork.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);

        var result = await new CourseService(unitOfWork.Object).UpdateAsync(new SaveCourseDto
        {
            Id = 7, CourseCode = "CS101", Name = "New", Credits = 4
        });

        result.Succeeded.Should().BeTrue();
        course.Name.Should().Be("New");
        course.Credits.Should().Be(4);
        courses.Verify(repository => repository.Update(course), Times.Once);
    }

    [Fact]
    [Trait("TestCase", "TC05")]
    public async Task CreateAsync_DuplicateCourseCode_ReturnsFailureWithoutPersisting()
    {
        var courses = new Mock<ICourseRepository>();
        courses.Setup(repository => repository.CourseCodeExistsAsync("CS101")).ReturnsAsync(true);
        var unitOfWork = CreateUnitOfWork(courses: courses);

        var result = await new CourseService(unitOfWork.Object).CreateAsync(new SaveCourseDto
        {
            CourseCode = "CS101", Name = "Programming", Credits = 3
        });

        result.Succeeded.Should().BeFalse();
        courses.Verify(repository => repository.AddAsync(It.IsAny<Course>()), Times.Never);
    }

    [Fact]
    [Trait("TestCase", "TC05")]
    public async Task DeleteAsync_CourseWithDependencies_ReturnsFailureWithoutDeleting()
    {
        var course = new Course { Id = 7, CourseCode = "CS101", Name = "Programming", Credits = 3 };
        var courses = new Mock<ICourseRepository>();
        courses.Setup(repository => repository.GetByIdAsync(7)).ReturnsAsync(course);
        var sections = new Mock<IClassSectionRepository>();
        sections.Setup(repository => repository.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<ClassSection, bool>>>()
            )).ReturnsAsync(new[] { new ClassSection { Id = 1, CourseId = 7 } });
        var unitOfWork = CreateUnitOfWork(courses: courses, sections: sections);

        var result = await new CourseService(unitOfWork.Object).DeleteAsync(7);

        result.Succeeded.Should().BeFalse();
        courses.Verify(repository => repository.Remove(It.IsAny<Course>()), Times.Never);
    }

    private static CreateStudentDto StudentDto(string code) => new()
    {
        StudentCode = code, FullName = "Test Student", DateOfBirth = new DateTime(2000, 1, 1),
        Gender = "Other", Email = "student@example.com", Major = "Software", EnrollmentYear = 2024
    };

    private static Mock<IUnitOfWork> CreateUnitOfWork(
        Mock<IStudentRepository>? students = null,
        Mock<ICourseRepository>? courses = null,
        Mock<IClassSectionRepository>? sections = null)
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(work => work.Students).Returns((students ?? new Mock<IStudentRepository>()).Object);
        unitOfWork.SetupGet(work => work.Courses).Returns((courses ?? new Mock<ICourseRepository>()).Object);
        unitOfWork.SetupGet(work => work.ClassSections).Returns((sections ?? new Mock<IClassSectionRepository>()).Object);
        return unitOfWork;
    }
}
