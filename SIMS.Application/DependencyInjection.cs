using Microsoft.Extensions.DependencyInjection;
using SIMS.Application.Interfaces;
using SIMS.Application.Services;

namespace SIMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IStudentService, StudentService>();
        services.AddScoped<IStudentAccountCreationService, StudentAccountCreationService>();
        services.AddScoped<IFacultyService, FacultyService>();
        services.AddScoped<ICourseService, CourseService>();
        services.AddScoped<IEnrollmentService, EnrollmentService>();
        services.AddScoped<IStudentRegistrationFacade, StudentRegistrationFacade>();
        services.AddScoped<IGradeService, GradeService>();
        services.AddScoped<IDashboardService, DashboardService>();
        return services;
    }
}
