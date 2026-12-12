using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SIMS.Persistence.Data;

namespace SIMS.Persistence.Migrations;

[DbContext(typeof(ApplicationDbContext))]
[Migration("20261210130000_TranslateSeededStringsToEnglish")]
public sealed class TranslateSeededStringsToEnglish : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [Courses] SET [Name] = N'Programming Fundamentals' WHERE [CourseCode] = N'PRG101' AND [Name] = N'Lập trình cơ bản';
            UPDATE [Courses] SET [Description] = N'Introduction to programming' WHERE [CourseCode] = N'PRG101' AND [Description] = N'Nhập môn lập trình';
            UPDATE [Courses] SET [Name] = N'Database Systems' WHERE [CourseCode] = N'DBS201' AND [Name] = N'Cơ sở dữ liệu';
            UPDATE [Courses] SET [Description] = N'SQL and database design' WHERE [CourseCode] = N'DBS201' AND [Description] = N'SQL và thiết kế CSDL';
            UPDATE [Courses] SET [Name] = N'Advanced Application Programming' WHERE [CourseCode] = N'APD301' AND [Name] = N'Lập trình ứng dụng nâng cao';
            UPDATE [Courses] SET [Description] = N'Clean architecture and ASP.NET Core' WHERE [CourseCode] = N'APD301' AND [Description] = N'Clean Architecture, ASP.NET Core';
            UPDATE [Courses] SET [Name] = N'Principles of Marketing' WHERE [CourseCode] = N'MKT101' AND [Name] = N'Nguyên lý Marketing';
            UPDATE [Courses] SET [Description] = N'Marketing fundamentals' WHERE [CourseCode] = N'MKT101' AND [Description] = N'Marketing căn bản';
            UPDATE [Courses] SET [Name] = N'Fundamentals of Accounting' WHERE [CourseCode] = N'ACC101' AND [Name] = N'Kế toán căn bản';
            UPDATE [Courses] SET [Description] = N'Principles of accounting' WHERE [CourseCode] = N'ACC101' AND [Description] = N'Nguyên lý kế toán';
            UPDATE [Courses] SET [Name] = N'Academic English' WHERE [CourseCode] = N'ENG201' AND [Name] = N'Tiếng Anh chuyên ngành';
            UPDATE [Courses] SET [Description] = N'English for academic study' WHERE [CourseCode] = N'ENG201' AND [Description] = N'Academic English';

            UPDATE [Students] SET [Gender] = N'Male' WHERE [Gender] = N'Nam';
            UPDATE [Students] SET [Gender] = N'Female' WHERE [Gender] = N'Nữ';
            UPDATE [Students] SET [Gender] = N'Other' WHERE [Gender] = N'Khác';

            UPDATE sections SET [Schedule] = translations.EnglishSchedule
            FROM [ClassSections] AS sections
            INNER JOIN [Courses] AS courses ON courses.[Id] = sections.[CourseId]
            INNER JOIN (VALUES
                (N'PRG101', N'HK1-2025', N'Thứ 2, 07:30-10:30', N'Monday, 07:30-10:30'),
                (N'DBS201', N'HK1-2025', N'Thứ 4, 13:00-16:00', N'Wednesday, 13:00-16:00'),
                (N'MKT101', N'HK1-2025', N'Thứ 6, 07:30-10:30', N'Friday, 07:30-10:30'),
                (N'APD301', N'HK1-2026', N'Thứ 3, 07:30-11:30', N'Tuesday, 07:30-11:30'),
                (N'ACC101', N'HK1-2026', N'Thứ 5, 13:00-15:00', N'Thursday, 13:00-15:00'),
                (N'ENG201', N'HK1-2026', N'Thứ 7, 07:30-09:30', N'Saturday, 07:30-09:30')
            ) AS translations(CourseCode, Semester, VietnameseSchedule, EnglishSchedule)
                ON translations.CourseCode = courses.[CourseCode]
                AND translations.Semester = sections.[Semester]
                AND translations.VietnameseSchedule = sections.[Schedule];
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally left unchanged: reversing display text could overwrite values
        // that users edited after this translation migration was applied.
    }
}
