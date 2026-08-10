# Changes in this version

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
