using SIMS.Domain.Entities;

namespace SIMS.Domain.Interfaces;

public interface IStudentRepository : IGenericRepository<Student>
{
    Task<(IReadOnlyList<Student> Items, int TotalCount)> GetPagedAsync(string? search, string? major, int page, int pageSize);
    Task<Student?> GetByUserIdAsync(string userId);
    Task<Student?> GetWithEnrollmentsAsync(int studentId);
    Task<bool> StudentCodeExistsAsync(string code);
    Task<IReadOnlyList<string>> GetExistingStudentCodesAsync(IReadOnlyCollection<string> codes);
}

public interface IFacultyRepository : IGenericRepository<Faculty>
{
    Task<Faculty?> GetByUserIdAsync(string userId);
}

public interface ICourseRepository : IGenericRepository<Course>
{
    Task<bool> CourseCodeExistsAsync(string code);
}

public interface IClassSectionRepository : IGenericRepository<ClassSection>
{
    Task<IEnumerable<ClassSection>> GetAllWithDetailsAsync(string? semester = null);
    Task<IReadOnlyList<string>> GetSemestersAsync();
    Task<IEnumerable<ClassSection>> GetByFacultyAsync(int facultyId);
    Task<ClassSection?> GetWithRegisteredEnrollmentsAsync(int id);
    Task<ClassSection?> GetWithEnrollmentsAsync(int id);
}

public interface IEnrollmentRepository : IGenericRepository<Enrollment>
{
    Task<IReadOnlyList<Enrollment>> GetRecentAsync(int count);
    Task<IEnumerable<Enrollment>> GetActiveByStudentAsync(int studentId);
    Task<IReadOnlySet<int>> GetRegisteredClassSectionIdsAsync(int studentId);
    Task<int> GetRegisteredCountAsync(int classSectionId);
    Task<Enrollment?> GetByStudentAndClassSectionAsync(int studentId, int classSectionId);
    Task<IReadOnlyList<Enrollment>> GetForGradeUpdateAsync(int classSectionId, IReadOnlyCollection<int> enrollmentIds);
    Task<bool> IsRegisteredAsync(int studentId, int courseId, string semester);
}

public interface IGradeRepository : IGenericRepository<Grade>
{
    Task<Grade?> GetByEnrollmentAsync(int enrollmentId);
}
