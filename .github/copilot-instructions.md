# Copilot Instructions

## Project Guidelines
- For completed training labs, when asked to commit, create and push a branch named `lab-n-final`, where n is the finished lab number and normally increments from the previous lab branch.
- Example: if the previous lab branch was `lab-1-final`, the next lab branch should be `lab-2-final`.
- In changes.md, add a section for the lab branch with a brief description of the changes made in that lab. Include a list of files added or modified, and any relevant notes about the changes.

## Branch Policy
- Lab branches are permanent starting points so students can skip ahead to any lab. Each `lab-n-final` branch must remain on the remote and must never be deleted.
- Do NOT open a pull request for lab branches, and do NOT merge them into `main` or into each other. Push the branch only.
- After pushing, report the branch name only. Do not surface or suggest a "create pull request" link.

## Project Layout
- All projects must live inside the repository root (`HRManagement-Copilot-Course`). Never reference a project from a path outside the repository.
- The unit test project is `HRManagement.UnitTests/HRManagement.UnitTests.csproj`, referenced from `HRManagement.sln` with a relative path inside the repository.
- Verify the solution builds and tests run before committing a lab branch.