# Changes

## lab-6-final

This version removes redundant work from time-entry retrieval and pins the previously unprotected behavioral contract of `TimeTrackingService.GetTimeEntries` with tests.

Files added:

- HRManagement.UnitTests/Services/TimeEntryRetrievalContractTests.cs — four tests pinning the observable contract of `GetTimeEntries`: eager-snapshot isolation, source ordering, exact-match filtering, and shallow-copy reference identity.

Files modified:

- Services/TimeTrackingService.cs — `GetTimeEntries` reduced from sixteen lines to a single `timeEntries.Where(entry => entry.EmployeeId == employeeId).ToList()`; extracted a private `GetFilePath()` helper used by both `LoadTimeEntriesFromFile` and `SaveTimeEntriesToFile`.
- changes.md — this entry.

Notes:

- The redundancy: `GetTimeEntries` built a `result` list by looping `timeEntries` and adding matches, then allocated a second list `finalResult` and copied `result` into it element-by-element with no transformation, and returned the second list. The entire second pass and its allocation were dead work. Both lists also started at capacity zero and grew by repeated reallocation.
- Three behaviors had to be preserved exactly and constrained the refactor. Ordering is source order — no sort exists in the method, and `Where` preserves it. Filtering is exact `EmployeeId` equality with no null or date predicates. The result shape is an eagerly materialized snapshot typed `IEnumerable<TimeEntry>`, which is why `ToList()` is mandatory rather than cosmetic.
- The `ToList()` is the load-bearing part of the change. Returning the deferred `Where(...)` directly would compile, satisfy the signature, and read as a cleaner "simplification", but would silently convert the result from a snapshot into a live view over the service's internal list — a later `AddTimeEntry` would retroactively alter a sequence a caller already received, and every re-enumeration would re-filter.
- That risk was confirmed rather than assumed. Temporarily removing `.ToList()` and re-running the suite left all 45 pre-existing tests green; only the new `GetTimeEntries_ResultIsSnapshot_UnaffectedByLaterAdd` failed, expecting one entry and observing two. Eager materialization was therefore entirely unprotected before this lab. The existing `TimeTrackingService_*` tests all call `.ToList()` on the result immediately, which masks deferred execution by construction.
- The other three new tests pin invariants that were likewise unasserted: insertion order is checked with deliberately non-monotonic dates (March, January, February) so that any future sort would fail rather than coincidentally pass; filtering is checked with interleaved employee ids plus the empty-result case; and `ReferenceEquals` pins the copy as shallow, since callers receive the service's own `TimeEntry` instances and mutating one through the returned sequence is visible to the service.
- The new tests reuse the `RunInTempDataDirectory` helper pattern established in `NullPayloadValidationTests`, redirecting the current directory so the file-backed constructor loads an isolated `Data/timeEntries.json`.
- No existing test was modified. That was the acceptance criterion for the refactor: the 45 pre-existing tests passing untouched is the evidence that ordering, filtering, and result shape are unchanged.
- A stale-build trap surfaced during verification and is worth recording. The test runner's "Building Test Projects" step rebuilds only the test project, so the first full-suite run after editing `Services/TimeTrackingService.cs` executed the new tests against a stale `HRManagement` assembly and reported a phantom failure. An explicit full-solution build cleared it. Phantom failures after main-project edits should be re-checked with a full build before being treated as real.
- Left deliberately out of scope: `EmployeeService.GetEmployees()` returns the live internal list, the opposite of `TimeTrackingService.GetTimeEntries`, and the pre-existing test `GetEmployees_ModifyingReturnedList_ReflectsInService` documents that behavior. The inconsistency between the two services predates this lab and changing it would alter `EmployeeService` semantics, which this lab does not touch.
- Verified before committing: `HRManagement.sln` builds clean, and all 49 tests pass (`Failed: 0, Passed: 49, Skipped: 0`) — the 45 pre-existing tests plus 4 new ones.

## lab-5-final

This version resolves every nullability warning in the `HRManagement` project by correcting the declared contracts, and validates the JSON payloads that previously produced null collections.

Files added:

- HRManagement.UnitTests/Services/NullPayloadValidationTests.cs — tests covering null and whitespace JSON payloads for both file-backed services, the `AddEmployee`/`AddTimeEntry`/`DeleteTimeEntriesForEmployee` paths that previously threw, and the nullable `GetEmployee` contract.

Files modified:

- Models/Employee.cs — `FirstName`, `LastName`, and `Position` are initialized to `string.Empty`.
- Services/EmployeeService.cs — `LoadEmployeesFromFile` annotated with `[MemberNotNull(nameof(employees))]`; the `timeTrackingService` field is now `TimeTrackingService?`; `DeserializeObject` result null-coalesced to an empty list; `Path.GetDirectoryName` result declared `string?` and guarded before `Directory.CreateDirectory`; `GetEmployee` now returns `Employee?`.
- Services/TimeTrackingService.cs — `LoadTimeEntriesFromFile` annotated with `[MemberNotNull(nameof(timeEntries))]`; `DeserializeObject` result null-coalesced; same `GetDirectoryName` guard.
- Pages/Employees/Create.cshtml.cs — `Employee` default-initialized.
- Pages/Employees/Details.cshtml.cs, Pages/Employees/Edit.cshtml.cs, Pages/Employees/Delete.cshtml.cs — `Employee` default-initialized, and `OnGet` now null-checks a local before assigning the property.
- Pages/Reports/Payroll.cshtml.cs — `Payroll` is now nullable; `Employees` defaults to an empty list.
- Pages/Reports/TimeTracking.cshtml.cs — `TimeEntries` is now nullable.
- HRManagement.UnitTests/Pages/Employees/Edit.cshtmlTests.cs, .../Delete.cshtmlTests.cs, .../Reports/Payroll.cshtmlTests.cs — four assertions updated to the corrected contract.
- changes.md — this entry.

Notes:

- The 21 warnings collapsed into five root causes: uninitialized model and page-model properties, constructor analysis not following into the `Load*FromFile` helpers, unvalidated `JsonConvert.DeserializeObject` results, the duplicated `Path.GetDirectoryName` → `Directory.CreateDirectory` idiom, and `FirstOrDefault` returned through a non-nullable signature.
- `EmployeeService.GetEmployee` was the highest-leverage fix. It returned `employees.FirstOrDefault(...)` through a non-nullable `Employee` signature, so the declaration contradicted the behavior every caller already relied on — `DetailsModel.OnGet`, `EditModel.OnGet`, `DeleteModel.OnGet`, and `PayrollModel.OnGet` all null-check the result. Only the annotation was wrong.
- `[MemberNotNull]` was used instead of a field initializer or a null-forgiving operator. The fields genuinely are assigned on every path of the loader; CS8618's definite-assignment analysis simply does not follow into an ordinary helper method called from the constructor. The attribute states that contract rather than concealing the warning, which is why `EmployeeService` reported `employees` on both constructors but reported `timeTrackingService` on only the parameterless one — the DI constructor assigns it directly.
- Only the two `DeserializeObject` warnings represented a real latent `NullReferenceException`. A `Data/*.json` file containing the literal `null` or only whitespace deserialized to a null list, which then threw on the next `Add`, `RemoveAll`, or `foreach`. The remaining warnings were contract and annotation mismatches rather than live defects.
- Page-model `Employee` properties were default-initialized rather than made nullable because `Details.cshtml`, `Delete.cshtml`, and `Edit.cshtml` dereference `Model.Employee` directly. Making the property nullable would have pushed CS8602 into generated Razor view code, trading one warning for several. `PayrollModel.Payroll` and `TimeTrackingModel.TimeEntries` were made nullable instead, because those views already guard with `!= null` and "no employee selected" is a genuine state of those report pages.
- No warning was suppressed. There are no `#pragma warning disable` directives, no null-forgiving (`!`) operators on the fixed expressions, and no `NoWarn` entries.
- Four pre-existing tests asserted `Assert.IsNull` on page-model properties, effectively asserting the old null-leaking behavior. Correcting CS8618 invalidated them, so they now assert that the property is present but unpopulated (`Id == 0`), or empty for `PayrollModel.Employees`.
- Warnings in `HRManagement.UnitTests` (CS0105, CS8602, CS8605, CS8625, MSTEST0001, MSTEST0037) were left untouched by decision — this lab targets the `HRManagement` project only. Most stem from the reflection-based test helpers, where `PropertyInfo.GetValue` and `MethodInfo.Invoke` are inherently `object?`.
- Verified beyond the build: every affected page was exercised against a running instance — the employee list, details, edit, delete, and create pages returned 200, an unknown id returned 404, both report pages rendered with and without a selection, and the create and delete POST round-trips returned 302. The seeded `Data/employees.json` was restored afterward.
- `HRManagement.csproj` rebuilds with `0 Warning(s), 0 Error(s)` (previously 21 warnings), and all 45 tests pass (`Failed: 0, Passed: 45, Skipped: 0`), comprising the 38 pre-existing tests plus 7 new ones.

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
