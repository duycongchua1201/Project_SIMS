namespace SIMS.Domain.Interfaces;

public interface IUnitOfWork : IDisposable
{
    IStudentRepository Students { get; }
    IFacultyRepository Faculties { get; }
    ICourseRepository Courses { get; }
    IClassSectionRepository ClassSections { get; }
    IEnrollmentRepository Enrollments { get; }
    IGradeRepository Grades { get; }

    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    Task<int> SaveChangesAsync();
}

public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);
    Task RollbackAsync(CancellationToken cancellationToken = default);
}