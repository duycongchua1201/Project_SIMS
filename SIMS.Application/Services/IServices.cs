using SIMS.Application.Common;
using SIMS.Application.DTOs;

namespace SIMS.Application.Interfaces;

public interface IStudentService
{
    Task<PagedResult<StudentDto>> GetPagedAsync(string? search, string? major, int page, int pageSize);
    Task<StudentDto?> GetByIdAsync(int id);
    Task<StudentDto?> GetByUserIdAsync(string userId);
    // userId: ID of the previously created Identity account.
    Task<Result<StudentDto>> CreateAsync(CreateStudentDto dto, string userId);
    Task<Result> CreateBatchAsync(IEnumerable<(CreateStudentDto Dto, string UserId)> students);
    Task<Result> UpdateAsync(UpdateStudentDto dto);
    Task<Result> DeleteAsync(int id);
    Task<StudentTranscriptDto?> GetTranscriptAsync(int studentId);
}

public interface IFacultyService
{
    Task<IEnumerable<FacultyDto>> GetAllAsync();
    Task<FacultyDto?> GetByIdAsync(int id);
    Task<FacultyDto?> GetByUserIdAsync(string userId);
    Task<Result<FacultyDto>> CreateAsync(CreateFacultyDto dto, string userId);
    Task<Result> UpdateAsync(UpdateFacultyDto dto);
    Task<Result> DeleteAsync(int id);
    Task<IEnumerable<ClassSectionDto>> GetMyClassesAsync(int facultyId);
}

public interface ICourseService
{
    Task<IEnumerable<CourseDto>> GetAllAsync();
    Task<CourseDto?> GetByIdAsync(int id);
    Task<Result<CourseDto>> CreateAsync(SaveCourseDto dto);
    Task<Result> UpdateAsync(SaveCourseDto dto);
    Task<Result> DeleteAsync(int id);
}

public interface IEnrollmentService
{
    Task<IEnumerable<ClassSectionDto>> GetClassesForStudentAsync(int studentId, string? semester = null);
    Task<IReadOnlyList<string>> GetSemestersAsync();
    Task<IEnumerable<EnrollmentDto>> GetMyEnrollmentsAsync(int studentId);
}

public interface IStudentRegistrationFacade
{
    Task<Result> RegisterAsync(int studentId, int classSectionId);
    Task<Result> CancelAsync(int enrollmentId, int studentId);
}

public interface IGradeService
{
    Task<Result<List<GradeEntryDto>>> GetClassGradesAsync(int facultyId, int classSectionId);
    Task<Result> SaveGradesAsync(int facultyId, int classSectionId, IEnumerable<UpdateGradeDto> grades);
}

public interface IDashboardService
{
    Task<AdministratorDashboardDto> GetAdministratorDashboardAsync();
    Task<FacultyDashboardDto?> GetFacultyDashboardAsync(string userId);
    Task<StudentDashboardDto?> GetStudentDashboardAsync(string userId);
}
