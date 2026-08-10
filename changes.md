# Changes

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
