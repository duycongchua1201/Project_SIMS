using SIMS.Domain.Interfaces;
using Microsoft.EntityFrameworkCore.Storage;
using SIMS.Persistence.Data;

namespace SIMS.Persistence.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    private IStudentRepository? _students;
    private IFacultyRepository? _faculties;
    private ICourseRepository? _courses;
    private IClassSectionRepository? _classSections;
    private IEnrollmentRepository? _enrollments;
    private IGradeRepository? _grades;

    public UnitOfWork(ApplicationDbContext context) => _context = context;

    // Lazy initialization creates each repository only when first requested.
    public IStudentRepository Students => _students ??= new StudentRepository(_context);
    public IFacultyRepository Faculties => _faculties ??= new FacultyRepository(_context);
    public ICourseRepository Courses => _courses ??= new CourseRepository(_context);
    public IClassSectionRepository ClassSections => _classSections ??= new ClassSectionRepository(_context);
    public IEnrollmentRepository Enrollments => _enrollments ??= new EnrollmentRepository(_context);
    public IGradeRepository Grades => _grades ??= new GradeRepository(_context);

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
        new UnitOfWorkTransaction(await _context.Database.BeginTransactionAsync(cancellationToken));

    public async Task<int> SaveChangesAsync() => await _context.SaveChangesAsync();

    public void Dispose() => _context.Dispose();

    private sealed class UnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        private readonly IDbContextTransaction _transaction;

        public UnitOfWorkTransaction(IDbContextTransaction transaction) => _transaction = transaction;

        public Task CommitAsync(CancellationToken cancellationToken = default) =>
            _transaction.CommitAsync(cancellationToken);

        public Task RollbackAsync(CancellationToken cancellationToken = default) =>
            _transaction.RollbackAsync(cancellationToken);

        public ValueTask DisposeAsync() => _transaction.DisposeAsync();
    }
}
