# BC00611 screenshot evidence

Application URL observed: http://localhost:5133. The configured HTTPS profile is https://localhost:7288, but HTTPS was not verified in this run. Restore and build succeeded. See TEST_COUNTS.txt for actual test results and scope.

| Filename | Figure | English caption | Status |
|---|---|---|---|
| 11_database_diagram.png | 11 | SIMS database tables and foreign-key relationships. | Missing: no genuine diagram or Object Explorer capture obtained. |
| 12_student_service_ctor.png | 12 | StudentService receives its unit of work through constructor injection. | Missing: source verified, screenshot not captured. |
| 13_di_registration.png | 13 | Scoped service registrations configure application dependencies. | Missing: source verified, screenshot not captured. |
| 14a_login.png | 14 | The SIMS sign-in page. | Captured from the running application, copied from previous evidence. |
| 14b_access_denied.png | 14 | A student is denied access to an administrator page. | Missing: isolated UI test passed, screenshot not captured. |
| 14_login_and_access_denied.png | 14 | Authentication and access-denied pages. | Missing: denial screenshot unavailable. |
| 15a_student_list.png | 15 | Administrator student list with search and filtering. | Missing: administrator login test previously failed. |
| 15b_duplicate_student_code.png | 15 | Duplicate student code validation. | Missing: safe live validation not performed. |
| 15_student_list_and_duplicate.png | 15 | Student management and duplicate-code validation. | Missing: source screenshots unavailable. |
| 16_faculty_gradebook.png | 16 | Faculty grade entry for an assigned class. | Missing: faculty workflow not verified. |
| 17_student_dashboard.png | 17 | Student dashboard with academic information. | Missing: authenticated capture blocked by privacy safeguard. |
| 18_student_transcript.png | 18 | Student transcript and grades. | Missing: authenticated capture blocked by privacy safeguard. |
| 19a_csv_import_page.png | 19 | Student CSV import interface. | Missing: administrator workflow not verified. |
| 19b_csv_import_result.png | 19 | CSV import results. | Missing: no import into existing database; isolated database not available. |
| 19_csv_import_page_and_result.png | 19 | CSV import interface and results. | Missing: source screenshots unavailable. |
| 20_dotnet_test_summary.png | 20 | Automated test execution summary. | Missing: terminal screenshot not captured; text counts recorded separately. |
| 21_coverage.png | Optional | Automated test coverage report. | Missing: coverage was not collected. |
| 22_uitest_run.png | 22 | Student authorization UI test execution. | Missing: UI test passed but terminal screenshot not captured. |
| 23_student_list_after_large_import.png | 23 | Student list following a large import. | Missing: no import performed. |
| 24_student_search_large.png | 24 | Search results after a large import. | Missing: no import performed. |
| 25_student_timetable.png | 25 | Student timetable. | Missing: view exists but not captured. |

`students_10000.csv` contains 10,000 synthetic candidate rows followed by three deliberately invalid rows. It has not been imported or validated against the target database; collisions and full acceptance are not established. The import services limit input to 10,000 data rows, so this 10,003-row file cannot fulfill the requested successful bulk-import demonstration without changing the limit. Its password column contains only a synthetic test value, not an application credential. No CSV_IMPORT_STATS.txt is provided because no import or timing was performed.

No migrations, demo seeding, bulk import, or student creation was performed. Full UI testing was omitted because an existing test creates persistent data in the configured database. Login tests may update Identity state. The earlier administrator login test timed out and its cause remains unconfirmed. No application source files were changed. See ../../evidence/BC00611/SCREENSHOT_REPORT.md for source references and the earlier investigation.
