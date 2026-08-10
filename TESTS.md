# Tests — HRManagement

Purpose: document the testing strategy, how to run tests, test-data practices, and known gaps for the HRManagement solution.

## Scope and Purpose
- Verify business logic around Employees, Payroll, and TimeTracking.
- Provide fast, repeatable unit tests for core services (EmployeeService, TimeTrackingService, PayrollService) and focused Razor Page model tests for Reports and Employees pages.
- Define integration-style tests when filesystem persistence and end-to-end behavior must be validated.

## Prerequisites
- .NET 9 SDK installed and on PATH
- Restore NuGet packages: `dotnet restore` run at repo root
- Tests use MSTest (project: `HRManagement.UnitTests`) and may write to the local filesystem (Data/ directory) during execution.

## Test project structure
- HRManagement/ (application project)
- HRManagement.UnitTests/ (tests)
  - Services/EmployeeServiceTests.cs
  - Pages/Reports/Payroll.cshtmlTests.cs
  - Pages/Reports/TimeTracking.cshtmlTests.cs
  - Pages/Employees/Edit.cshtmlTests.cs
  - Pages/Employees/Delete.cshtmlTests.cs

The test project references the application project. Tests are written with MSTest and are located under `HRManagement.UnitTests`.

## Categories
- Unit tests: fast, isolated tests that exercise a single class or method without external dependencies (use in-memory data or temporary directories).
- Integration tests: verify filesystem persistence, JSON serialization boundaries, and end-to-end page-model behavior against the Data/ files.

Tagging conventions:
- Use naming to indicate intent: `Unit` vs `Integration` in class or method names when needed.

## Running tests

From the repository root:

- Run all tests:

```
dotnet test ./HRManagement.UnitTests/HRManagement.UnitTests.csproj --no-build
```

- Run tests and build first:

```
dotnet test
```

- Run a specific test by fully-qualified name:

```
dotnet test --filter FullyQualifiedName~Namespace.ClassName.TestMethod
```

- In Visual Studio: use Test Explorer; you can run, debug, and group tests there.

## Test-data setup and cleanup

Many tests interact with files under the `Data/` directory (employees.json, timeEntries.json). To avoid test interference and flakiness:

- Prefer per-test temporary directories: use `Path.GetTempPath()` and `Guid.NewGuid()` to create an isolated working directory and call `Directory.SetCurrentDirectory(tempDir)` for the duration of the test. Clean up in a finally block.
- Do not rely on a shared `Data/` directory under the repo root during parallel test execution.
- Tests that intentionally verify persistence should assert file contents and then delete the created files.
- If a test needs to simulate malformed JSON or read-only files, create that condition explicitly in the temp directory and assert the service behavior.

Example pattern (pseudocode):

1. create tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())
2. Directory.CreateDirectory(tempDir)
3. Directory.SetCurrentDirectory(tempDir)
4. Arrange files under `Data/` as needed
5. Run test actions
6. finally { Directory.SetCurrentDirectory(original); Directory.Delete(tempDir, true); }

## Regression-test conventions
- Tests should be deterministic and self-contained. Avoid shared global state.
- Do not weaken assertions to make tests pass. If a test is failing, update code or test to reflect intended behavior.
- Prefer explicit assertions on values, counts, and side-effects (e.g., file content and existence).
- Name tests clearly: MethodName_StateUnderTest_ExpectedBehavior.
- For flaky tests: mark with `[Ignore]` only after documenting the root cause and creating a ticket to fix.

## Current coverage and known gaps
- Current status: 27 tests, all passing (`Failed: 0, Passed: 27, Skipped: 0`).
- Automated coverage is not recorded here. Use a coverage tool (coverlet, Visual Studio code coverage, or Azure Pipelines coverage tasks) to measure exact percentages.

Known behavioral gaps (recommended to add tests):
- EmployeeService: ID-generation edge cases (after deletions, with non-sequential IDs), handling of malformed employees.json, behavior when file write fails, and concurrency stress tests for AddEmployee.
- PayrollService: null employee handling, zero/negative/very large salary arithmetic, and rounding/precision checks.
- TimeTrackingService: validation for negative hours, null entries, returned-collection immutability, and persistence directory creation.
- Razor Page models: error handling when underlying services throw, and boundary cases for report generation (zero-time entries, zero salary employees).

## Troubleshooting
- Tests that fail due to missing types (reflection-based tests): ensure the application project builds and the test project references it. Run `dotnet build` and then `dotnet test`.
- File I/O failures: confirm that tests are running with permissions to create/delete temp directories. Use per-test temp dirs to avoid permission/service conflicts.
- Flaky tests that interact with the same Data/ files: isolate tests by using unique temp directories and ensure cleanup.
- Skipped tests: inspect `[Ignore]`/`[Skip]` attributes or test initialization logic that short-circuits. Re-enable only after fixing the underlying cause.
- Tests do not run / no assemblies resolve: the test project requires the `Microsoft.NET.Test.Sdk` package. Without it, package dependencies are not resolvable by the test host and the run silently produces no results.
- Web project fails to compile with test attribute errors: the `HRManagement.UnitTests` folder lives under the web project root, so `HRManagement.csproj` must exclude it via `Compile/Content/EmbeddedResource/None Remove="HRManagement.UnitTests\**"`.

## CI recommendations
- Run `dotnet test` on each PR with `--no-restore --no-build` if the build step runs earlier in the pipeline; otherwise run full `dotnet test`.
- Publish coverage with coverlet and fail the build when critical regression tests fail.

## Contact / Next steps
- If you want, I can add a set of new unit tests that cover the high-priority gaps (ID uniqueness after delete, PayrollService edge cases, malformed JSON handling). Indicate which area to prioritize.
