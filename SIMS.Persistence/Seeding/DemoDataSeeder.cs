using Microsoft.EntityFrameworkCore;
using SIMS.Application.Common;
using SIMS.Domain.Entities;
using SIMS.Persistence.Data;

namespace SIMS.Persistence.Seeding;

public sealed class DemoDataSeeder
{
    private readonly ApplicationDbContext _context;

    public DemoDataSeeder(ApplicationDbContext context) => _context = context;

    public async Task SeedAsync(
        IReadOnlyDictionary<string, string> userIds, CancellationToken cancellationToken = default)
    {
        var facultySeeds = new[]
        {
            ("GV001", "Nguyễn Văn An", "Software Engineering", "faculty@sims.com"),
            ("GV002", "Trần Thị Bình", "Business", "gv002@sims.com")
        };
        var faculties = new Dictionary<string, Faculty>(StringComparer.Ordinal);
        foreach (var seed in facultySeeds)
        {
            var faculty = await _context.Set<Faculty>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(item => item.FacultyCode == seed.Item1, cancellationToken);
            if (faculty is null)
            {
                faculty = new Faculty
                {
                    FacultyCode = seed.Item1,
                    FullName = seed.Item2,
                    Department = seed.Item3,
                    Email = seed.Item4,
                    UserId = userIds.TryGetValue(seed.Item4, out var facultyUserId)
                        ? facultyUserId
                        : string.Empty
                };
                _context.Set<Faculty>().Add(faculty);
            }

            if (!faculty.IsDeleted)
                faculties.TryAdd(seed.Item1, faculty);
        }

        var studentSeeds = new[]
        {
            ("SE00001", "Lê Minh Tuấn", "student@sims.com", "Software Engineering", 2023),
            ("SE11111", "Phạm Quốc Huy", "se11111@sims.com", "Software Engineering", 2023),
            ("SE22222", "Võ Thanh Hà", "se22222@sims.com", "Software Engineering", 2023),
            ("SE33333", "Đặng Gia Bảo", "se33333@sims.com", "Software Engineering", 2024),
            ("SE44444", "Bùi Khánh Linh", "se44444@sims.com", "Software Engineering", 2024),
            ("BA55555", "Ngô Thu Trang", "ba55555@sims.com", "Business", 2023),
            ("BA66666", "Hoàng Đức Anh", "ba66666@sims.com", "Business", 2023),
            ("BA77777", "Lý Mỹ Duyên", "ba77777@sims.com", "Business", 2024),
            ("BA88888", "Đỗ Hải Nam", "ba88888@sims.com", "Business", 2024),
            ("BA99999", "Trịnh Bảo Châu", "ba99999@sims.com", "Business", 2024)
        };
        var students = new List<Student>();
        for (var index = 0; index < studentSeeds.Length; index++)
        {
            var seed = studentSeeds[index];
            var student = await _context.Set<Student>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(item => item.StudentCode == seed.Item1, cancellationToken);
            if (student is null)
            {
                student = new Student
                {
                    StudentCode = seed.Item1,
                    FullName = seed.Item2,
                    DateOfBirth = new DateTime(2004, 1, 1).AddDays(index * 37),
                    Gender = index % 2 == 0 ? "Male" : "Female",
                    PhoneNumber = $"09012345{index:00}",
                    Address = "Cần Thơ",
                    Email = seed.Item3,
                    Major = seed.Item4,
                    EnrollmentYear = seed.Item5,
                    UserId = userIds.TryGetValue(seed.Item3, out var studentUserId)
                        ? studentUserId
                        : string.Empty
                };
                _context.Set<Student>().Add(student);
            }

            if (!student.IsDeleted)
                students.Add(student);
        }

        var courseSeeds = new[]
        {
            ("PRG101", "Programming Fundamentals", 3, "Introduction to programming"),
            ("DBS201", "Database Systems", 3, "SQL and database design"),
            ("APD301", "Advanced Application Programming", 4, "Clean architecture and ASP.NET Core"),
            ("MKT101", "Principles of Marketing", 3, "Marketing fundamentals"),
            ("ACC101", "Fundamentals of Accounting", 2, "Principles of accounting"),
            ("ENG201", "Academic English", 2, "English for academic study")
        };
        var courses = new Dictionary<string, Course>(StringComparer.Ordinal);
        foreach (var seed in courseSeeds)
        {
            var course = await _context.Set<Course>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(item => item.CourseCode == seed.Item1, cancellationToken);
            if (course is null)
            {
                course = new Course
                {
                    CourseCode = seed.Item1,
                    Name = seed.Item2,
                    Credits = seed.Item3,
                    Description = seed.Item4
                };
                _context.Set<Course>().Add(course);
            }

            if (!course.IsDeleted)
                courses.TryAdd(seed.Item1, course);
        }
        await _context.SaveChangesAsync(cancellationToken);

        const string pastSemester = "HK1-2025";
        const string currentSemester = "HK1-2026";
        var sectionSeeds = new[]
        {
            ("PRG101", "GV001", pastSemester, 40, "Monday, 07:30-10:30"),
            ("DBS201", "GV001", pastSemester, 40, "Wednesday, 13:00-16:00"),
            ("MKT101", "GV002", pastSemester, 40, "Friday, 07:30-10:30"),
            ("APD301", "GV001", currentSemester, 30, "Tuesday, 07:30-11:30"),
            ("ACC101", "GV002", currentSemester, 3, "Thursday, 13:00-15:00"),
            ("ENG201", "GV002", currentSemester, 40, "Saturday, 07:30-09:30")
        };
        var sections = new List<ClassSection?>();
        foreach (var seed in sectionSeeds)
        {
            if (!courses.TryGetValue(seed.Item1, out var course) ||
                !faculties.TryGetValue(seed.Item2, out var faculty))
            {
                sections.Add(null);
                continue;
            }

            var section = await _context.Set<ClassSection>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(item =>
                    item.CourseId == course.Id && item.Semester == seed.Item3, cancellationToken);
            if (section is null)
            {
                section = new ClassSection
                {
                    CourseId = course.Id,
                    FacultyId = faculty.Id,
                    Semester = seed.Item3,
                    MaxStudents = seed.Item4,
                    Schedule = seed.Item5
                };
                _context.Set<ClassSection>().Add(section);
            }

            sections.Add(section.IsDeleted ? null : section);
        }
        await _context.SaveChangesAsync(cancellationToken);

        var enrollments = new List<(Enrollment Enrollment, bool IsGradedSemester)>();
        foreach (var student in students)
        {
            var pastSectionCount = student.StudentCode == "SE00001" ? 2 : 3;
            for (var index = 0; index < Math.Min(pastSectionCount, sections.Count); index++)
            {
                if (sections[index] is not { } section)
                    continue;

                var result = await EnsureEnrollmentAsync(student.Id, section, cancellationToken);
                if (result.IsNew)
                    enrollments.Add((result.Enrollment, true));
            }
        }

        foreach (var student in students.Take(5))
            if (sections.Count > 3 && sections[3] is { } currentSection)
                await EnsureEnrollmentAsync(student.Id, currentSection, cancellationToken);

        var random = new Random(42);
        foreach (var (enrollment, isGradedSemester) in enrollments)
        {
            if (!isGradedSemester ||
                await _context.Set<Grade>().IgnoreQueryFilters()
                    .AnyAsync(grade => grade.EnrollmentId == enrollment.Id, cancellationToken))
                continue;

            var processScore = Score(random);
            var midtermScore = Score(random);
            var finalScore = Score(random);
            var total = GradeCalculator.CalculateTotal(processScore, midtermScore, finalScore);
            _context.Set<Grade>().Add(new Grade
            {
                EnrollmentId = enrollment.Id,
                ProcessScore = processScore,
                MidtermScore = midtermScore,
                FinalScore = finalScore,
                TotalScore10 = total,
                Score4 = total.HasValue ? GradeCalculator.ToScale4(total.Value) : null
            });
        }
        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<(Enrollment Enrollment, bool IsNew)> EnsureEnrollmentAsync(
        int studentId, ClassSection section, CancellationToken cancellationToken)
    {
        var enrollment = await _context.Set<Enrollment>().IgnoreQueryFilters()
            .FirstOrDefaultAsync(item =>
                item.StudentId == studentId && item.ClassSectionId == section.Id, cancellationToken);
        if (enrollment is null)
        {
            enrollment = new Enrollment
            {
                StudentId = studentId,
                ClassSectionId = section.Id,
                EnrolledAt = section.Semester == "HK1-2025"
                    ? new DateTime(2025, 8, 20)
                    : DateTime.UtcNow,
                Status = EnrollmentStatus.Registered
            };
            _context.Set<Enrollment>().Add(enrollment);
            await _context.SaveChangesAsync(cancellationToken);
            return (enrollment, true);
        }

        return (enrollment, false);
    }

    private static double Score(Random random) =>
        Math.Round(4 + random.NextDouble() * 6, 1);
}
