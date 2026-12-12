using Microsoft.EntityFrameworkCore;
using SIMS.Domain.Entities;
using SIMS.Domain.Interfaces;
using SIMS.Persistence.Data;

namespace SIMS.Persistence.Repositories;

public class StudentRepository : GenericRepository<Student>, IStudentRepository
{
    public StudentRepository(ApplicationDbContext context) : base(context) { }

    public async Task<(IReadOnlyList<Student> Items, int TotalCount)> GetPagedAsync(
        string? search, string? major, int page, int pageSize)
    {
        var query = _dbSet.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var keyword = search.Trim();
            query = query.Where(s => s.FullName.Contains(keyword) || s.StudentCode.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(major))
            query = query.Where(s => s.Major == major);

        var totalCount = await query.CountAsync();
        var students = await query.OrderBy(s => s.StudentCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (students, totalCount);
    }

    public async Task<Student?> GetByUserIdAsync(string userId) =>
        await _dbSet.FirstOrDefaultAsync(s => s.UserId == userId);

    public async Task<Student?> GetWithEnrollmentsAsync(int studentId) =>
        await _dbSet
            .Include(s => s.Enrollments.Where(e => e.Status != EnrollmentStatus.Cancelled))
                .ThenInclude(e => e.ClassSection).ThenInclude(c => c.Course)
            .Include(s => s.Enrollments.Where(e => e.Status != EnrollmentStatus.Cancelled))
                .ThenInclude(e => e.Grade)
            .FirstOrDefaultAsync(s => s.Id == studentId);

    public async Task<bool> StudentCodeExistsAsync(string code) =>
        await _dbSet.AnyAsync(s => s.StudentCode == code);

    public async Task<IReadOnlyList<string>> GetExistingStudentCodesAsync(IReadOnlyCollection<string> codes) =>
        await _dbSet.AsNoTracking()
            .Where(s => codes.Contains(s.StudentCode))
            .Select(s => s.StudentCode)
            .ToListAsync();
}

public class FacultyRepository : GenericRepository<Faculty>, IFacultyRepository
{
    public FacultyRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Faculty?> GetByUserIdAsync(string userId) =>
        await _dbSet.FirstOrDefaultAsync(f => f.UserId == userId);
}

public class CourseRepository : GenericRepository<Course>, ICourseRepository
{
    public CourseRepository(ApplicationDbContext context) : base(context) { }

    public async Task<bool> CourseCodeExistsAsync(string code) =>
        await _dbSet.AnyAsync(c => c.CourseCode == code);
}

public class ClassSectionRepository : GenericRepository<ClassSection>, IClassSectionRepository
{
    public async Task<IEnumerable<ClassSection>> GetAllWithDetailsAsync(string? semester = null)
    {
        var query = _dbSet.AsNoTracking()
            .Include(c => c.Course)
            .Include(c => c.Faculty)
            .Include(c => c.Enrollments.Where(e => e.Status == EnrollmentStatus.Registered))
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(semester))
            query = query.Where(c => c.Semester == semester);

        return await query.ToListAsync();
    }

    public async Task<IReadOnlyList<string>> GetSemestersAsync() =>
        await _dbSet.AsNoTracking()
            .Select(c => c.Semester)
            .Distinct()
            .OrderBy(semester => semester)
            .ToListAsync();

    public ClassSectionRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IEnumerable<ClassSection>> GetByFacultyAsync(int facultyId) =>
        await _dbSet.AsNoTracking()
            .Include(c => c.Course)
            .Include(c => c.Enrollments)
                .ThenInclude(enrollment => enrollment.Student)
            .Include(c => c.Enrollments)
                .ThenInclude(enrollment => enrollment.Grade)
            .Where(c => c.FacultyId == facultyId)
            .ToListAsync();

    public async Task<ClassSection?> GetWithEnrollmentsAsync(int id) =>
        await _dbSet
            .Include(c => c.Course)
            .Include(c => c.Faculty)
            .Include(c => c.Enrollments).ThenInclude(e => e.Student)
            .Include(c => c.Enrollments).ThenInclude(e => e.Grade)
            .FirstOrDefaultAsync(c => c.Id == id);

    public async Task<ClassSection?> GetWithRegisteredEnrollmentsAsync(int id) =>
        await _dbSet.AsNoTracking()
            .Include(c => c.Enrollments.Where(e => e.Status == EnrollmentStatus.Registered))
                .ThenInclude(e => e.Student)
            .Include(c => c.Enrollments.Where(e => e.Status == EnrollmentStatus.Registered))
                .ThenInclude(e => e.Grade)
            .FirstOrDefaultAsync(c => c.Id == id);
}

public class EnrollmentRepository : GenericRepository<Enrollment>, IEnrollmentRepository
{
    public EnrollmentRepository(ApplicationDbContext context) : base(context) { }

    public async Task<IReadOnlyList<Enrollment>> GetRecentAsync(int count) =>
        await _dbSet.AsNoTracking()
            .Include(e => e.Student)
            .Include(e => e.ClassSection).ThenInclude(section => section.Course)
            .Where(e => e.Status != EnrollmentStatus.Cancelled)
            .OrderByDescending(e => e.CreatedAt)
            .Take(count)
            .ToListAsync();

    public async Task<IEnumerable<Enrollment>> GetActiveByStudentAsync(int studentId) =>
        await _dbSet.AsNoTracking()
            .Include(e => e.ClassSection).ThenInclude(c => c.Course)
            .Include(e => e.Grade)
            .Where(e => e.StudentId == studentId && e.Status != EnrollmentStatus.Cancelled)
            .ToListAsync();

    public async Task<IReadOnlySet<int>> GetRegisteredClassSectionIdsAsync(int studentId) =>
        (await _dbSet.AsNoTracking()
            .Where(e => e.StudentId == studentId && e.Status == EnrollmentStatus.Registered)
            .Select(e => e.ClassSectionId)
            .ToListAsync())
        .ToHashSet();

    public Task<int> GetRegisteredCountAsync(int classSectionId) =>
        _dbSet.CountAsync(e =>
            e.ClassSectionId == classSectionId && e.Status == EnrollmentStatus.Registered);

    public Task<Enrollment?> GetByStudentAndClassSectionAsync(int studentId, int classSectionId) =>
        _dbSet.FirstOrDefaultAsync(e =>
            e.StudentId == studentId && e.ClassSectionId == classSectionId);

    public async Task<IReadOnlyList<Enrollment>> GetForGradeUpdateAsync(
        int classSectionId, IReadOnlyCollection<int> enrollmentIds) =>
        await _dbSet.Include(e => e.Grade)
            .Where(e => e.ClassSectionId == classSectionId && enrollmentIds.Contains(e.Id))
            .ToListAsync();

    public async Task<bool> IsRegisteredAsync(int studentId, int courseId, string semester) =>
        await _dbSet.AnyAsync(e =>
            e.StudentId == studentId &&
            e.Status == EnrollmentStatus.Registered &&
            e.ClassSection.CourseId == courseId &&
            e.ClassSection.Semester == semester);
}

public class GradeRepository : GenericRepository<Grade>, IGradeRepository
{
    public GradeRepository(ApplicationDbContext context) : base(context) { }

    public async Task<Grade?> GetByEnrollmentAsync(int enrollmentId) =>
        await _dbSet.FirstOrDefaultAsync(g => g.EnrollmentId == enrollmentId);
}
