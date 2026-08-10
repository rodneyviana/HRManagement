# HRManagement Tests

Automated test documentation for the HRManagement Razor Pages application.

## Prerequisites

- .NET 9 SDK
- Visual Studio 2022 (optional, for __Test Explorer__)

No database, network access, or external service is required. Tests exercise the JSON-backed services directly.

## Project structure

```
HRManagement.csproj                      Razor Pages application
tests/HRManagement.Tests/
    HRManagement.Tests.csproj            xUnit test project (net9.0)
    DeleteModelTests.cs
    EmployeeControllerTests.cs
    EmployeeServiceTests.cs
    EmployeeValidationTests.cs
    PayrollServiceTests.cs
    RazorPageModelTests.cs
    ReportControllerTests.cs
    TimeTrackingServiceTests.cs
```

The test project references the application project. `HRManagement.csproj` excludes `tests\**` so application builds do not compile test sources.

### Dependencies

| Package | Version |
| --- | --- |
| `xunit` | 2.9.2 |
| `xunit.runner.visualstudio` | 2.8.2 |
| `Microsoft.NET.Test.Sdk` | 17.12.0 |

No mocking library is used. Tests construct real services against temporary directories.

## Commands

Run all tests:

```powershell
dotnet test .\tests\HRManagement.Tests\HRManagement.Tests.csproj
```

Run in Release (recommended while the app is running under IIS Express/Debug, which locks `bin\Debug` output):

```powershell
dotnet test .\tests\HRManagement.Tests\HRManagement.Tests.csproj --configuration Release
```

Run a single class:

```powershell
dotnet test .\tests\HRManagement.Tests\HRManagement.Tests.csproj --filter "FullyQualifiedName~EmployeeControllerTests"
```

In Visual Studio, load `tests/HRManagement.Tests/HRManagement.Tests.csproj` in the solution and use __Test Explorer__. If the Error List attributes test files to `HRManagement`, reload the solution; the test project owns those files.

## Data isolation

Every test that touches persistence:

1. Creates a unique directory under `Path.GetTempPath()`.
2. Writes only its own `employees.json` / `timeEntries.json`.
3. Constructs services with the data-directory constructor (`new EmployeeService(dataDirectory)`, `new TimeTrackingService(dataDirectory)`).
4. Reconstructs the service to verify persistence across restarts.
5. Deletes the directory in `Dispose()` or a `finally` block.

Committed files under `Data/` are never modified. Tests have no ordering dependencies and can run in parallel across classes.

## Test categories and current coverage

Current status: **41 passed, 0 failed, 0 skipped**.

### Employee service and ID generation — `EmployeeServiceTests.cs`

| Test | Verifies |
| --- | --- |
| `AddEmployee_WhenFileDoesNotExist_StartsAtOneAndPersistsSequence` | Missing storage starts at ID 1; sequence survives reload |
| `AddEmployee_WithLegacyJson_UsesMaximumExistingId` | Legacy array format derives the next ID from max ID, not count |
| `AddEmployee_WithPersistedSequence_UsesPersistedNextId` | Persisted `NextEmployeeId` wins when higher than existing IDs |
| `DeleteThenCreate_DoesNotReuseOrCollideWithEmployeeId` | Delete-then-create neither collides nor reuses IDs, before and after reload |
| `GetEmployee_ReturnsMatchOrNull` | Lookup returns the match or `null` |
| `UpdateEmployee_ChangesFieldsAndPersistsThem` | All editable fields persist across reload |
| `DeleteEmployee_RemovesEmployeeAndPersistsRemoval` | Removal persists; unrelated employees remain |
| `UnknownUpdateAndDelete_LeaveStorageUnchanged` | Unknown IDs leave the JSON file byte-identical |
| `GetEmployees_ReturnsMembershipSnapshot` | Mutating the returned list does not change service membership |
| `ConcurrentAdds_AssignUniqueSequentialIds` | Parallel adds produce unique sequential IDs and persist all records |

### Payroll calculation — `PayrollServiceTests.cs`

`CalculatePayroll_AppliesExpectedFormula` is a `[Theory]` covering `1000`, `1234.56`, and `0.01`, asserting exact decimal values for base salary, 10% bonus, 20% tax, and net salary.

### Time-entry retrieval — `TimeTrackingServiceTests.cs`

| Test | Verifies |
| --- | --- |
| `GetTimeEntries_FiltersExactlyAndPreservesOrderAndDuplicates` | Exact `EmployeeId` match, source order, duplicates retained, empty for unknown IDs |
| `GetTimeEntries_ReturnsSnapshotOfCollectionMembership` | A previously returned list is unaffected by later additions |
| `AddTimeEntry_PersistsAfterServiceReload` | Added entries survive service reconstruction |
| `NullJson_LoadsAsEmptyCollection` | JSON `null` loads as an empty collection |
| `PageModel_PreservesNullBeforeQueryAndEmptyAfterUnmatchedQuery` | `TimeEntries` is `null` before a query and empty after an unmatched query |

### Model validation — `EmployeeValidationTests.cs`

| Test | Verifies |
| --- | --- |
| `Validate_RejectsMissingRequiredFieldsAndNonPositiveSalary` | Default employee reports errors for first name, last name, position, salary |
| `Validate_AcceptsCompleteEmployeeInput` | Fully populated employee validates cleanly |
| `Validate_RejectsNonPositiveSalary` | Salary `0` and `-1` are rejected |

### Employee API — `EmployeeControllerTests.cs`

| Test | Verifies |
| --- | --- |
| `GetEmployees_ReturnsOkWithEmployees` | `200` with the employee list |
| `GetEmployees_ReturnsOkWithEmptyListWhenNoEmployeesExist` | `200` with an empty list |
| `GetEmployee_ReturnsOkForMatchAndNotFoundForMissingId` | `200` for a match, `404` for an unknown ID |
| `CreateEmployee_ReturnsCreatedAndPersistsEmployee` | `201`, action name, route value, response body, and persistence |
| `UpdateEmployee_ReturnsNoContentAndPersistsChanges` | `204` and all fields persisted |
| `UpdateEmployee_ReturnsNotFoundForMissingId` | `404` for an unknown ID |
| `DeleteEmployee_ReturnsNoContentAndPersistsRemoval` | `204`, removal persisted, other employees untouched |
| `DeleteEmployee_ReturnsNotFoundForMissingId` | `404` for an unknown ID |

### Report API — `ReportControllerTests.cs`

| Test | Verifies |
| --- | --- |
| `GetPayrollReport_ReturnsCalculatedPayrollForExistingEmployee` | Payroll values for an existing employee |
| `GetPayrollReport_ReturnsNotFoundForMissingEmployee` | `404` for an unknown employee |
| `GetTimeTrackingReport_ReturnsOnlyMatchingEntries` | Only matching entries returned |
| `GetTimeTrackingReport_ReturnsOkWithEmptyListForUnknownEmployee` | `200` with an empty list, not `404` |

### Razor Pages — `RazorPageModelTests.cs`, `DeleteModelTests.cs`

| Test | Verifies |
| --- | --- |
| `Create_OnPostWithInvalidModelState_ReturnsPageWithoutPersisting` | Invalid POST redisplays the page and writes nothing |
| `Create_OnPostWithValidModel_RedirectsAndPersists` | Valid POST redirects to `Index` and persists |
| `Details_OnGetReturnsNotFoundForUnknownId` | `NotFound()` for an unknown ID |
| `Edit_OnGetReturnsNotFoundForUnknownId` | `NotFound()` for an unknown ID |
| `Edit_OnPostWithInvalidModelState_ReturnsPageWithoutUpdating` | Invalid POST does not modify stored data |
| `Payroll_OnGetWithoutSelection_LoadsEmployeesAndLeavesPayrollNull` | Employee list loads; `Payroll` stays `null` |
| `GetThenPost_DeletesEmployeeUsingBoundId` | Delete GET populates the bound `Id`; POST deletes and redirects |

## Known gaps

Not currently covered:

- **HTTP integration**: routing, `MapControllers()`, JSON model binding, automatic `[ApiController]` `400` responses, and response serialization. Controller actions are invoked directly.
- **Route/body ID mismatch**: `UpdateEmployee(id, body)` validates the route ID but updates using the body ID. The intended contract should be defined before a test is added.
- **Razor form binding**: `Edit.cshtml` posts no hidden `Employee.Id`; tests assign the ID directly instead of exercising real form binding.
- **Time-entry concurrency**: `TimeTrackingService` does not synchronize `AddTimeEntry()` or its file writes.
- **Malformed/partial JSON**: recovery behavior is unspecified (fail fast vs. empty collection).
- **Employee JSON edge cases**: `Employees: null` in current format, persisted `NextEmployeeId` lower than max ID, `int.MaxValue` overflow, unwritable directories, leftover temp files.
- **Shallow snapshot**: `GetEmployees()` returns a new list but the same employee references; mutating an element changes in-memory state without saving.
- **Rounding policy**: payroll performs no currency rounding.
- **Browser concerns**: client-side validation scripts, rendered HTML, antiforgery tokens, authentication/authorization.
- **Performance**: large JSON collections and multi-process writes.

## Adding a regression test

1. Pick the class matching the layer under test, or add a new `*Tests.cs` file in `tests/HRManagement.Tests`.
2. Create an isolated temp directory and delete it in `Dispose()`/`finally`.
3. Seed only the JSON the test needs, in the format the test targets (legacy array or current store object).
4. Construct the real service with the data-directory constructor; pass it into the controller or PageModel under test.
5. Assert the immediate result (value, status/result type) **and** the persistence boundary by reconstructing the service.
6. Run the focused class, then the full suite:

```powershell
dotnet test .\tests\HRManagement.Tests\HRManagement.Tests.csproj --configuration Release --filter "FullyQualifiedName~YourTests"
dotnet test .\tests\HRManagement.Tests\HRManagement.Tests.csproj --configuration Release
```

### Handling failures

If a new test fails, do not weaken the assertion, relax an expected value, or delete the case. Record the observed behavior, decide whether the test or the application encodes the intended contract, and fix the implementation when the test is correct. Failures in the gap areas above — route/body mismatch, missing edit IDs, concurrent time-entry writes, malformed JSON — should be treated as evidence of implementation defects.
