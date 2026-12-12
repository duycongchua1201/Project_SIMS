# BC00611 screenshot and verification report

Date: 2026-12-11. Target solution: `Project_SIMS/Project_SIMS.sln`. The nested `SIMS.sln` is a separate, older solution and is not the target.

## Build, runtime and tests

- `dotnet build Project_SIMS/Project_SIMS.sln --nologo`: succeeded, 0 warnings, 0 errors.
- The configured web application started on localhost:5133 using Development configuration. Migrations and demo-data seeding were disabled. Its startup service nevertheless checks the three Identity roles and creates missing roles; all three already existed when checked, and startup logs showed role queries. LocalDB connectivity and the actual login page were verified.
- `SIMS.Tests`: 37 passed, 0 failed, 0 skipped. These tests include in-memory database and mocked dependencies, so they do not establish full real-database workflow correctness.
- UI tests, isolated student authorization test: 1 passed, 0 failed, 0 skipped. This test logs in as a configured student and checks redirection to access denied when visiting the administrator student page.
- UI tests, isolated administrator login test: 0 passed, 1 failed, 0 skipped. Selenium timed out waiting for a URL containing `/Home`; this does not establish why login did not reach the expected URL. A combined run of these two tests also produced 1 pass and 1 failure, with the admin test timing out looking for the login field. These runs overlap and must not be added as distinct test cases.
- The full UI suite was not run: `StudentList_AdminAddsStudent_SearchFindsStudent` creates a persistent student. No bulk import or grade write was performed. Authentication attempts can themselves update Identity lockout or login state; no claim of zero database writes is made.

## Implementation inventory

| Feature | Evidence | Status |
|---|---|---|
| Authentication and role restrictions | `Student Information Management System/Controllers/AccountController.cs`; `StudentController.cs:26`; `GradeController.cs:9` | Student login and denial verified by UI test; admin login test failed, faculty login not tested. |
| Student listing, search, major filter and pagination | `Student Information Management System/Controllers/StudentController.cs:25`; `SIMS.Application/Services/StudentService.cs:16` | Implemented; live administrator workflow not verified. |
| Duplicate student code check | `SIMS.Application/Services/StudentService.cs:38`; `SIMS.Persistence/Configurations/StudentConfiguration.cs:14` | Service check and unique index configured; live validation not captured. |
| Faculty gradebook | `Student Information Management System/Controllers/GradeController.cs:30`; `Views/Grade/GradeSheet.cshtml` | Implemented; not verified live or saved. |
| Student dashboard and transcript | `Student Information Management System/Controllers/HomeController.cs:21`; `Controllers/StudentController.cs:190`; `Views/Student/MyTranscript.cshtml` | Implemented; live pages not captured. |
| CSV preview and import | `Student Information Management System/Controllers/CsvDataController.cs`; `SIMS.Infrastructure/CsvDataService.cs` | Implemented, not tested against existing database. |

## Figure mapping

| Figure | Required filename | What it proves and source/page | Status |
|---|---|---|---|
| 11 | Figure_11_Database_Diagram.png | Actual database relationships, `SIMS.Persistence/Data/ApplicationDbContext.cs` and database foreign keys | Missing. Schema queried read-only but no diagram was captured. No EF Power Tools config found. |
| 12 | Figure_12_StudentService_DI.png | Constructor injection of `IUnitOfWork`, `SIMS.Application/Services/StudentService.cs:10-14` | Missing. Source verified; screenshot capture blocked by privacy safeguard. |
| 13 | Figure_13_Dependency_Registration.png | Scoped registrations, `SIMS.Application/DependencyInjection.cs:9-19` and `SIMS.Persistence/DependencyInjection.cs:31-34` | Missing. Source verified; screenshot capture blocked by privacy safeguard. |
| 14a | Figure_14a_Login.png | Actual running `/Account/Login` page | Captured and visually checked. |
| 14b | Figure_14b_Access_Denied.png | Student denied administrator `/Student` page | Missing. The isolated UI test passed, but no screenshot was captured. |
| 15a | Figure_15a_Student_List.png | Administrator student list | Missing. Administrator login test failed. |
| 15b | Figure_15b_Student_Search.png | Search or filter | Missing. Administrator login test failed. |
| 15c | Figure_15c_Duplicate_StudentCode.png | Duplicate validation | Missing. No safe live validation was performed. |
| 16 | Figure_16_Faculty_Gradebook.png | Faculty class grades and entry | Missing. Faculty authentication and safe capture were not verified. |
| 17 | Figure_17_Student_Dashboard.png | Student dashboard | Missing. Authenticated-page capture was blocked by privacy safeguard. |
| 18 | Figure_18_Student_Transcript.png | Student transcript | Missing. Authenticated-page capture was blocked by privacy safeguard. |
| 19a | Figure_19a_CSV_Import.png | CSV import page | Missing. Administrator login test failed. |
| 19b | Figure_19b_CSV_Import_Result.png | Actual import results and timing | Missing. No disposable database was provided and no import into the existing database was authorized. |

## Database schema

The live database was queried using SQL Server catalog views, without modifying schema. Foreign keys among the requested entities are: `ClassSections.CourseId → Courses.Id`, `ClassSections.FacultyId → Faculties.Id`, `Enrollments.ClassSectionId → ClassSections.Id`, `Enrollments.StudentId → Students.Id`, and `Grades.EnrollmentId → Enrollments.Id`. Identity foreign keys also exist. These relationships are not a rendered diagram and do not prove other model assumptions. The context accepts `DbContextOptions<ApplicationDbContext>` and registers configurations from its assembly. A design-time factory was not added.

## Claims verification

| Claim | Source, class or method | Assessment |
|---|---|---|
| SOLID principles | `SIMS.Application/Services/StudentService.cs`, `StudentService` constructor; `SIMS.Application/Interfaces` | Partially verified: dependency inversion through interfaces is demonstrated, but the full set of SOLID principles is not established by these examples alone. |
| Repository and Unit of Work | `SIMS.Persistence/Repositories/UnitOfWork.cs`, `UnitOfWork`; `SIMS.Persistence/Repositories/SpecificRepositories.cs`; `SIMS.Domain/Interfaces/Repositories.cs` | Verified in source: services use a unit of work and repositories. |
| Facade | `SIMS.Application/Services/StudentRegistrationFacade.cs`, `StudentRegistrationFacade.RegisterAsync` | Partially verified: a named facade coordinates registration checks and persistence; its suitability as a complete subsystem facade is interpretive. |
| Strategy | Source search for Strategy | Not found. No strategy-pattern claim established. |
| Page Object | `Project_SIMS/SIMS.UiTests/Pages/LoginPage.cs`, `LoginPage`; `Pages/StudentListPage.cs` | Verified: page classes encapsulate selectors and actions used by UI tests. |
| CSV parsing and validation | `SIMS.Infrastructure/CsvDataService.cs`, `PreviewAsync`, `ImportAsync`, `ValidateAsync`; `SIMS.Infrastructure/StudentCsvImportService.cs`, `ImportAsync` | Verified in source; a real bulk import was not executed. |
| Grade validation and GPA | `SIMS.Application/Services/GradeService.cs`, `SaveGradesAsync`; `SIMS.Application/Common/GradeCalculator.cs`, `CalculateTotal`, `CalculateCpa` | Verified in source: scores are checked from 0 to 10 and weighted, with a credit-weighted four-point calculation. Live grade changes not tested. |
| Role-based access | `Student Information Management System/Controllers/StudentController.cs`, `Index`; `Controllers/GradeController.cs`, class authorization | Verified in source and student denial UI test; other roles not fully verified. |

## CSV format and limit

The general student CSV workflow expects headers `StudentCode,FullName,DateOfBirth,Gender,PhoneNumber,Address,Email,Major,EnrollmentYear,Password`. PhoneNumber and Address are optional headers in `CsvDataService`; the other headers are required. `StudentCsvImportService` requires all ten headers. Both contain a maximum of 10,000 data rows. A file containing at least 10,000 valid rows plus additional invalid rows exceeds that limit. No execution time, success count, or rejection count was measured.

## Report completion checklist

- [ ] Capture a diagram from the real database schema and verify its foreign keys.
- [ ] Capture source screenshots for constructor injection and registration.
- [ ] Capture the genuine denial page and privacy-safe student dashboard/transcript.
- [ ] Resolve administrator access without changing real passwords, then capture list, search, duplicate validation and import page.
- [ ] Verify faculty credentials and capture the genuine gradebook without saving invented grades.
- [ ] Obtain an approved isolated database before import testing; reconcile the requested row count with the 10,000-row limit.
- [ ] Investigate the isolated administrator UI test failure and rerun safe tests.
- [ ] Do not claim the missing screenshots, bulk timing, or unverified workflows as completed.

## Files created or changed

- `evidence/BC00611/Figure_14a_Login.png`: actual login screenshot.
- `evidence/BC00611/SCREENSHOT_REPORT.md`: this report.
- `.claude/launch.json`: local preview configuration for the existing web application.
- No application source files were modified. Build and test commands may update generated `bin` and `obj` outputs.
