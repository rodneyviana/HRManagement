# Original Lab Final Record

## Purpose

This branch preserves the cumulative result of following **GitHub Copilot in Visual Studio — Participant Hands-on Lab Guide V4** against the original HRManagement application. It is an archival reference for the original course implementation and is **not intended to be opened as a pull request or merged into another development line**.

This record describes evidence present in the repository. It does not claim that missing artifacts, interactive Copilot exercises, Azure deployment, or manual browser checks were completed when no durable evidence is available.

## Repository snapshot

- Application: ASP.NET Core Razor Pages with attribute-routed API controllers
- Target framework: .NET 9
- Persistence: Entity Framework Core 9 with SQL Server; SQLite is used by automated tests
- Local data transition: one-time development import from `Data/legacy/*.json`
- Azure target: Linux App Service, Azure SQL Database, Log Analytics, and Application Insights through Bicep and Azure Developer CLI

## Lab evidence matrix

| Lab | Guide objective | Repository evidence | Assessment |
| --- | --- | --- | --- |
| 1. Discover and document architecture | Create architecture documentation and six Mermaid diagrams | `docs/architecture.md` and six files under `docs/diagrams/` | **Present but stale.** The documents still describe JSON-backed singleton services and missing controller mapping. The current application uses scoped EF Core services and calls `MapControllers()`. |
| 2. Investigate API endpoint reachability | Map controller endpoints with a minimal startup change | `Program.cs` registers controllers and calls `app.MapControllers()` | **Implemented.** Automated controller tests exercise actions directly; no durable HTTP endpoint capture is present. |
| 3. Repair employee ID generation | Prevent deletion followed by creation from reusing or colliding with IDs | SQL identity keys in the EF Core model and `EmployeeServiceTests.DeleteThenCreate_DoesNotReuseDeletedEmployeeId` | **Implemented in the final SQL design.** Database-generated identity replaces the original JSON ID algorithm. |
| 4. Improve nullability and validation | Apply focused nullability and validation fixes without blanket suppression | Initialized required strings and data annotations in `Models/Employee.cs`; nullable handling in page models; nullable enabled in project files | **Implemented.** Final build results are recorded below. |
| 5. Refactor and test time-entry retrieval | Remove redundant processing while preserving behavior | `TimeTrackingService.GetTimeEntries()` performs one filtered, ordered EF Core query; report/controller tests cover retrieval | **Implemented, then adapted to SQL persistence.** |
| 6. Generate tests and create `TESTS.md` | Add maintainable automated coverage and test documentation | `tests/HRManagement.Tests/`, SQLite fixture, and `TESTS.md` | **Tests implemented; documentation stale.** All 44 tests pass against the final implementation, but `TESTS.md` still describes JSON-backed tests and a file that is no longer present. |
| 7. Replace JSON persistence with SQL Server | Add SQL-backed persistence, migration/import strategy, tests, and SQL model documentation | `HrDbContext`, entity configurations, EF migration, SQL-backed services, `DatabaseInitializer`, `LegacyJsonImporter`, SQL Server configuration, and SQLite-backed tests | **Implementation present; required documentation incomplete.** `SQL Server Model.md` is absent. Normal service paths use SQL; JSON remains only as a development import source. |
| 8. Provision and deploy to Azure with Bicep | Add App Service/Azure SQL infrastructure, `azure.yaml`, and deployment guidance | `infra/`, `azure.yaml`, and `DEPLOY.md` | **Artifacts present.** Bicep and deployment validation results are recorded below; no claim of a live Azure deployment is made. |
| 9. Create C# repository instructions | Add reviewed repository-wide Copilot instructions | No `.github/copilot-instructions.md` is present | **Not evidenced.** |
| 10. Improve Razor Pages presentation | Improve responsive, accessible presentation while preserving behavior | Updated shared layout, employee/report pages, `wwwroot/css/site.css`, and restored client libraries | **Implemented in source.** No before/after screenshot or durable manual accessibility report is present. |
| 11. Extend Copilot with MCP and skills | Assess MCP tools and add the HRManagement review skill | No `.github/skills/hrmanagement-review/SKILL.md` is present | **Not evidenced.** |
| 12. Capstone | Complete one verified improvement with tests, documentation, and residual-risk evidence | No separately identified capstone record is present | **Not evidenced as a distinct lab.** Some cumulative changes may satisfy parts of the workflow, but they are not labeled as the capstone. |

## Material final-state changes

### Application and persistence

- Controllers are reachable because endpoint mapping is enabled in `Program.cs`.
- `EmployeeService` and `TimeTrackingService` use `HrDbContext` rather than rewriting JSON files.
- EF Core configurations define SQL keys, relationships, constraints, indexes, precision, and concurrency tokens.
- The initial migration creates the SQL schema.
- Development startup can migrate the database and import legacy JSON exactly when the employee table is empty.
- Production-style startup can disable application-managed migrations so the runtime identity only needs data access.

### Correctness and validation

- Employee text properties are initialized and marked required.
- Salary requires a positive decimal value.
- Database-generated employee IDs avoid the original count-based collision/reuse defect.
- API actions translate common database constraint and concurrency failures into actionable HTTP responses.
- Time entries are filtered and ordered in the database.

### Tests

- The main converted suite uses an in-memory SQLite connection for isolated EF Core behavior.
- Coverage includes employee CRUD and identity behavior, validation, payroll, API controllers, report behavior, and Razor Page models.
- The suite contains 44 passing tests. The delete-page regression test was converted from its obsolete JSON setup to the shared SQLite fixture during final validation.
- The test project is not listed in `HRManagement.sln`; it must be run directly by project path unless added to the solution.

### Azure deployment

- Subscription-scope Bicep creates a resource group and composes monitoring, App Service, and Azure SQL modules.
- Managed identity and Microsoft Entra authentication are the default database-access design.
- Secret parameters are marked secure and parameter examples are intended to contain no credentials.
- `DEPLOY.md` covers CLI setup, provisioning, deployment, migration, verification, diagnostics, cleanup, and secret handling.

## Verification

The validation commands and their results are updated as part of the archival commit:

| Check | Command | Result |
| --- | --- | --- |
| Application build | `dotnet build HRManagement.csproj` | **Passed** with no reported compilation errors |
| Automated tests | `dotnet test tests/HRManagement.Tests/HRManagement.Tests.csproj --no-restore` | **Passed:** 44 total, 44 passed, 0 failed, 0 skipped |
| Bicep compilation | `az bicep build --file infra/main.bicep` | **Passed**; Azure CLI reported only that a newer Bicep CLI release is available |
| Diff whitespace review | `git -c core.whitespace=cr-at-eol diff --check` | **Passed** with no whitespace errors |
| Secret-pattern review | Repository scan of files to be committed | **Passed:** no likely literal credential assignments found |

## Known gaps and residual risks

1. `docs/architecture.md` and its Mermaid diagrams do not reflect the SQL-backed final state.
2. `TESTS.md` contains pre-SQL descriptions and historical test counts.
3. `SQL Server Model.md`, `.github/copilot-instructions.md`, and `.github/skills/hrmanagement-review/SKILL.md` are missing.
4. The test project is not included in `HRManagement.sln`.
5. No durable evidence confirms a live Azure deployment, browser-based workflow verification, accessibility audit, MCP exercise, or distinct capstone demonstration.
6. The repository contains generated client libraries under `wwwroot/lib`; their licensing and update process remain governed by `libman.json` and the upstream packages.

## Branch policy

`original-lab-final` is a documentation and archival branch. Keep it as a stable reference for the original lab implementation; do not use it as a pull-request branch.
