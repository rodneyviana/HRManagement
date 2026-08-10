# Changes

## lab-4-final

This version repairs employee ID generation and cascades employee deletion to time entries.

Files added:

- HRManagement.UnitTests/Services/EmployeeIdGenerationTests.cs — regression tests covering delete-middle, delete-highest, empty-list, on-disk persistence, cascade deletion, and cascade-absent safety.

Files modified:

- Services/EmployeeService.cs — `AddEmployee` now derives the ID from `employees.Max(e => e.Id) + 1` instead of `employees.Count + 1`; added a second constructor accepting `TimeTrackingService`; `DeleteEmployee` now cascades to time entries.
- Services/TimeTrackingService.cs — added `DeleteTimeEntriesForEmployee(int employeeId)`, which removes all matching entries and persists only when something was removed.
- changes.md — this entry.

Notes:

- The defect: `AddEmployee` assigned `employees.Count + 1`, which assumes `Count == max(Id)`. `DeleteEmployee` removes a record without renumbering, breaking that assumption. Deleting a middle employee and then adding one produced two records sharing the same ID. Because `GetEmployee`, `UpdateEmployee`, and `DeleteEmployee` all resolve with `FirstOrDefault`, the duplicate silently shadowed the newer record, and `SaveEmployeesToFile` persisted the corruption to `employees.json`.
- Cascade deletion was added because `DeleteEmployee` previously left `timeEntries.json` untouched. Orphaned entries meant a later employee could inherit a departed employee's hours through `TimeTrackingService.GetTimeEntries`, and therefore through payroll and time reports.
- `EmployeeService` keeps its original parameterless constructor and gains a second constructor taking `TimeTrackingService`. This was required rather than a defaulted parameter: `EmployeeServiceTests` builds the service with `Activator.CreateInstance(serviceType)` and 16 test call sites use `new EmployeeService()`, and `Activator.CreateInstance(Type)` does not bind optional parameters. ASP.NET Core DI selects the greediest resolvable constructor, so the running application gets the cascade automatically while all existing tests continue to compile and pass.
- Known gap — ID reuse is NOT fixed. This is the accepted limitation of the max-based approach: deleting the highest-numbered employee frees that ID, and the next insert reissues it. Uniqueness is guaranteed, but a retired ID can be reassigned to a different person. Eliminating reuse requires a persisted monotonic counter in `employees.json`, which would be a breaking storage-format change.
- Fail-first verified: with both defects reintroduced, three of the new tests failed (duplicate ID 3 in memory, duplicate ID 3 persisted to disk, and two orphaned time entries). The delete-highest test correctly continued to pass, since that scenario produces reuse rather than duplication.
- The solution builds cleanly and all 38 tests pass (`Failed: 0, Passed: 38, Skipped: 0`), comprising the 32 pre-existing tests plus 6 new ones.

## lab-3-final

This version makes the attribute-routed API controllers reachable and adds regression coverage for the routing configuration.

Files added:

- HRManagement.UnitTests/ReportEndpointRoutingTests.cs — MSTest integration tests that assert the `ReportController` endpoints are present in the routing table and that the app still serves its Razor Pages.

Files modified:

- Program.cs — added `app.MapControllers()` after `app.MapRazorPages()`, and appended `public partial class Program { }` so the test host can use `WebApplicationFactory<Program>`.
- HRManagement.UnitTests/HRManagement.UnitTests.csproj — added the `Microsoft.AspNetCore.Mvc.Testing` package.
- changes.md — this entry.

Notes:

- `Program.cs` called `builder.Services.AddControllers()` but never called `app.MapControllers()`, so no controller endpoints were added to the routing table and every `api/...` route returned 404. `Controllers/ReportController.cs` is fully attribute-routed (`[Route("api/[controller]")]`), so the single `MapControllers()` call is sufficient — no route template or DI changes were needed.
- `Controllers/EmployeeController.cs` also becomes reachable, because `MapControllers()` maps every attribute-routed controller. This is expected.
- The tests deliberately avoid asserting `200 OK`. `EmployeeService` loads `Data/employees.json` relative to the current directory and falls back to an empty list when the file is missing, so under the test host a request for a valid employee can legitimately return `404` — indistinguishable from the unmapped-route defect. Two data-independent assertions are used instead: an `EndpointDataSource` check that the route pattern is registered, and a request with a non-numeric id that must return `400` from `[ApiController]` model binding, which is only reachable once the endpoint has matched.
- Fail-first verified: with `app.MapControllers()` commented out, the three reachability tests failed with 404 while both Razor Pages tests continued to pass, confirming the tests isolate this specific defect.
- `Microsoft.AspNetCore.Mvc.Testing` is pinned to `9.0.0` rather than the latest `10.0.10`, which targets .NET 10, because the projects target `net9.0`.
- The solution builds cleanly and all 32 tests pass (`Failed: 0, Passed: 32, Skipped: 0`), covering the 27 pre-existing tests plus 5 new cases.

## lab-2-final

This version adds unit testing to the solution along with test documentation.

Files added:

- TESTS.md — testing guide covering purpose and scope, prerequisites, test-project structure, unit vs. integration categories, how to run all and targeted tests, test-data setup and cleanup, regression-test conventions, coverage and known gaps, and troubleshooting.
- HRManagement.UnitTests/ — new MSTest project with tests for `EmployeeService` and the `Payroll`, `TimeTracking`, `Edit`, and `Delete` page models.
- .github/copilot-instructions.md — repository Copilot instructions defining the lab branch and changelog conventions (replaces the former root-level `.copilot-instructions.md`).

Files modified:

- HRManagement.sln — added the `HRManagement.UnitTests` project.
- HRManagement.csproj — build/test-related adjustments.
- Properties/launchSettings.json — profile adjustments.
- Services/EmployeeService.cs — minor adjustments to support testability.
- Services/TimeTrackingService.cs — minor adjustments to support testability.
- changes.md — this entry.

Files removed:

- .copilot-instructions.md — superseded by `.github/copilot-instructions.md`.

Notes:

- The solution builds cleanly and all 27 tests pass (`Failed: 0, Passed: 27, Skipped: 0`).
- `HRManagement.sln` now references the test project at the in-repository path `HRManagement.UnitTests\HRManagement.UnitTests.csproj` (previously it pointed outside the repository).
- `HRManagement.csproj` excludes `HRManagement.UnitTests\**` from its compile/content globs.
- `HRManagement.UnitTests.csproj` adds `Microsoft.NET.Test.Sdk` and `IsTestProject`, without which the test host could not resolve dependencies.
- Fixed reversed `Assert.Contains`/`Assert.DoesNotContain` argument order in `DeleteEmployee_Existing_RemovesAndSavesToFile`.
- Known gaps are documented in `TESTS.md`, notably employee ID-generation collisions after deletes, payroll calculation edge cases, malformed JSON handling, and time-entry validation.

## lab-1-final

This version adds a documentation package under `docs/` with architecture narratives and Mermaid diagrams. Files added:

- docs/architecture.md — detailed narrative, embedded Mermaid diagrams, citations to source files, and a findings section (confirmed behavior, suspected defects, open questions).
- docs/high-level-architecture.mmd — high-level architecture diagram (Razor Pages, controllers, services, models, JSON persistence).
- docs/domain-model.mmd — class diagram for Employee, Payroll, and TimeEntry.
- docs/dependency-injection.mmd — DI registrations and constructor consumers.
- docs/employee-creation.mmd — sequence diagram for the employee creation flow.
- docs/payroll-reporting-flow.mmd — flowchart for the Payroll Razor Pages reporting flow.
- docs/request-pipeline.mmd — middleware order and the documented absence of MapControllers().

Notes:
- All diagrams embedded in `docs/architecture.md` exactly match the standalone `.mmd` files.
- No application code was changed. Documentation traces behavior to source files for auditability.

Purpose:
- This project is a training exercise for GitHub Copilot and is not intended for production use.

"Lab branch policy":
- Each finished lab is committed on a branch named `lab-N-final`, where `N` is the lab number. The branch for this deliverable will be `lab-1-final`. The repository owner can increment the lab number for subsequent lab commits.
