# HRManagement Architecture

## Scope

This document describes the architecture and behavior implemented by the current source code. It does not describe a target architecture. Each diagram is embedded below for standalone Markdown rendering and is also available as an editable Mermaid source file in this directory.

The solution contains one ASP.NET Core Web project targeting .NET 9. Razor Pages and controllers are registered, three concrete application services are singleton dependencies, and employee and time-entry state is stored in JSON files. Sources: [`HRManagement.sln`](../HRManagement.sln), [`HRManagement.csproj`](../HRManagement.csproj), and [`Program.cs`](../Program.cs).

## Diagram index

| View | Mermaid source | Primary implementation evidence |
| --- | --- | --- |
| High-level architecture | [`high-level-architecture.mmd`](high-level-architecture.mmd) | [`Program.cs`](../Program.cs), [`Pages/`](../Pages), [`Controllers/`](../Controllers), [`Services/`](../Services), [`Data/`](../Data) |
| Domain model | [`domain-model.mmd`](domain-model.mmd) | [`Models/Employee.cs`](../Models/Employee.cs), [`Models/Payroll.cs`](../Models/Payroll.cs), [`Models/TimeEntry.cs`](../Models/TimeEntry.cs) |
| Dependency injection | [`dependency-injection.mmd`](dependency-injection.mmd) | [`Program.cs`](../Program.cs), page-model and controller constructors |
| Employee creation | [`employee-creation.mmd`](employee-creation.mmd) | [`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml), [`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs), [`Services/EmployeeService.cs`](../Services/EmployeeService.cs) |
| Payroll reporting | [`payroll-reporting-flow.mmd`](payroll-reporting-flow.mmd) | [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml), [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs), [`Services/PayrollService.cs`](../Services/PayrollService.cs) |
| Request pipeline | [`request-pipeline.mmd`](request-pipeline.mmd) | [`Program.cs`](../Program.cs) |

## High-level architecture

The mapped user interface consists of Razor Pages. Employee pages call `EmployeeService`; reporting pages call the employee service and either payroll or time-tracking service. Attribute-routed controllers declare employee and reporting APIs, but the pipeline does not map controller endpoints. `EmployeeService` and `TimeTrackingService` retain deserialized lists in memory and persist complete lists to JSON; `PayrollService` performs an in-memory calculation. Sources: [`Program.cs`](../Program.cs), [`Pages/Employees/`](../Pages/Employees), [`Pages/Reports/`](../Pages/Reports), [`Controllers/EmployeeController.cs`](../Controllers/EmployeeController.cs), [`Controllers/ReportController.cs`](../Controllers/ReportController.cs), [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), [`Services/PayrollService.cs`](../Services/PayrollService.cs), and [`Services/TimeTrackingService.cs`](../Services/TimeTrackingService.cs).

```mermaid
flowchart LR
	User[Browser user]
	ApiClient[API client]

	subgraph Web[ASP.NET Core web application]
		Pipeline[HTTP request pipeline]
		Razor[Razor Pages UI]
		Controllers[Attribute-routed API controllers]

		subgraph SingletonServices[Singleton services]
			EmployeeService[EmployeeService]
			PayrollService[PayrollService]
			TimeTrackingService[TimeTrackingService]
		end

		subgraph Models[Models]
			Employee[Employee]
			Payroll[Payroll]
			TimeEntry[TimeEntry]
		end
	end

	EmployeesJson[(Data/employees.json)]
	TimeEntriesJson[(Data/timeEntries.json)]

	User --> Pipeline
	Pipeline -->|MapRazorPages| Razor
	ApiClient -. expected API request .-> Pipeline
	Pipeline -. no MapControllers call .-> Controllers

	Razor --> EmployeeService
	Razor --> PayrollService
	Razor --> TimeTrackingService
	Controllers --> EmployeeService
	Controllers --> PayrollService
	Controllers --> TimeTrackingService

	EmployeeService --> Employee
	PayrollService --> Employee
	PayrollService --> Payroll
	TimeTrackingService --> TimeEntry

	EmployeeService <-->|load and rewrite| EmployeesJson
	TimeTrackingService <-->|load and rewrite| TimeEntriesJson

	classDef unmapped fill:#fff4e5,stroke:#d97706,stroke-dasharray:5 5
	class Controllers unmapped
```

Source file: [`high-level-architecture.mmd`](high-level-architecture.mmd).

## Domain model

`Employee`, `Payroll`, and `TimeEntry` are independent classes in the current implementation. `Payroll.EmployeeId` and `TimeEntry.EmployeeId` imply associations to an employee identifier, but there are no navigation properties, collection properties, foreign-key constraints, or ORM mappings in these model classes. Sources: [`Models/Employee.cs`](../Models/Employee.cs), [`Models/Payroll.cs`](../Models/Payroll.cs), and [`Models/TimeEntry.cs`](../Models/TimeEntry.cs).

```mermaid
classDiagram
	class Employee {
		+int Id
		+string FirstName
		+string LastName
		+string Position
		+decimal Salary
	}

	class Payroll {
		+int EmployeeId
		+decimal BaseSalary
		+decimal Bonus
		+decimal Tax
		+decimal NetSalary
	}

	class TimeEntry {
		+int EmployeeId
		+DateTime Date
		+int HoursWorked
	}

	Employee "1" .. "0..*" Payroll : inferred by EmployeeId
	Employee "1" .. "0..*" TimeEntry : inferred by EmployeeId

	note for Payroll "NetSalary = BaseSalary + Bonus - Tax"
	note for Employee "Associations are conceptual only; no navigation properties are implemented"
```

`Payroll.NetSalary` is computed as `BaseSalary + Bonus - Tax`. Source: [`Models/Payroll.cs`](../Models/Payroll.cs), `Payroll.NetSalary`.

Source file: [`domain-model.mmd`](domain-model.mmd).

## Dependency injection

`Program.cs` registers `EmployeeService`, `PayrollService`, and `TimeTrackingService` as concrete singletons. Razor PageModels and controllers request these concrete classes through constructor injection. No service interfaces are registered. Sources: [`Program.cs`](../Program.cs), [`Pages/Employees/Index.cshtml.cs`](../Pages/Employees/Index.cshtml.cs), [`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs), [`Pages/Employees/Edit.cshtml.cs`](../Pages/Employees/Edit.cshtml.cs), [`Pages/Employees/Details.cshtml.cs`](../Pages/Employees/Details.cshtml.cs), [`Pages/Employees/Delete.cshtml.cs`](../Pages/Employees/Delete.cshtml.cs), [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs), [`Pages/Reports/TimeTracking.cshtml.cs`](../Pages/Reports/TimeTracking.cshtml.cs), [`Controllers/EmployeeController.cs`](../Controllers/EmployeeController.cs), and [`Controllers/ReportController.cs`](../Controllers/ReportController.cs).

```mermaid
flowchart TB
	Program[Program.cs service registrations]

	EmployeeService[EmployeeService\nSingleton]
	PayrollService[PayrollService\nSingleton]
	TimeTrackingService[TimeTrackingService\nSingleton]

	EmployeePages[Employee PageModels\nIndex, Create, Edit, Details, Delete]
	PayrollPage[PayrollModel]
	TimePage[TimeTrackingModel]
	EmployeeController[EmployeeController]
	ReportController[ReportController]

	Program -->|AddSingleton| EmployeeService
	Program -->|AddSingleton| PayrollService
	Program -->|AddSingleton| TimeTrackingService

	EmployeePages -->|constructor dependency| EmployeeService
	PayrollPage -->|constructor dependency| EmployeeService
	PayrollPage -->|constructor dependency| PayrollService
	TimePage -->|constructor dependency| EmployeeService
	TimePage -->|constructor dependency| TimeTrackingService
	EmployeeController -->|constructor dependency| EmployeeService
	ReportController -->|constructor dependency| EmployeeService
	ReportController -->|constructor dependency| PayrollService
	ReportController -->|constructor dependency| TimeTrackingService
```

Source file: [`dependency-injection.mmd`](dependency-injection.mmd).

## Employee creation flow

1. `/Employees/Create` renders a form whose inputs bind to `Employee.FirstName`, `Employee.LastName`, `Employee.Position`, and `Employee.Salary`. Each input has an HTML `required` attribute. Source: [`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml).
2. Inline JavaScript calls `form.checkValidity()` and cancels an invalid submission before the POST. Source: [`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml), submit-event listener.
3. On POST, `[BindProperty]` binds the form fields to `CreateModel.Employee`, and `CreateModel.OnPost()` returns the page when `ModelState.IsValid` is false. Source: [`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs), `CreateModel.Employee` and `CreateModel.OnPost()`.
4. A valid model is passed to `EmployeeService.AddEmployee(Employee)`. Source: [`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs), `CreateModel.OnPost()`.
5. `AddEmployee` assigns `employees.Count + 1`, appends the object to the in-memory list, and invokes `SaveEmployeesToFile()`. Source: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), `EmployeeService.AddEmployee()`.
6. `SaveEmployeesToFile()` serializes the complete list with `JsonConvert.SerializeObject` and synchronously overwrites `Data/employees.json` with `File.WriteAllText`. Source: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), `EmployeeService.SaveEmployeesToFile()`.
7. Control returns to `CreateModel.OnPost()`, which redirects to the sibling `Index` page. Source: [`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs), `CreateModel.OnPost()`.

```mermaid
sequenceDiagram
	actor User
	participant Form as Create.cshtml
	participant Page as CreateModel.OnPost
	participant Service as EmployeeService
	participant Memory as In-memory employee list
	participant Json as Data/employees.json

	User->>Form: Enter employee fields and submit
	Form->>Form: checkValidity()
	alt Browser validation fails
		Form-->>User: Prevent POST and show invalid feedback
	else Browser validation passes
		Form->>Page: POST /Employees/Create
		Page->>Page: Bind Employee and evaluate ModelState.IsValid
		alt ModelState is invalid
			Page-->>User: Return Page()
		else ModelState is valid
			Page->>Service: AddEmployee(Employee)
			Service->>Service: Set Id = employees.Count + 1
			Service->>Memory: Add employee
			Service->>Service: SaveEmployeesToFile()
			Service->>Json: Serialize full list and File.WriteAllText
			Json-->>Service: Write completes
			Service-->>Page: Return
			Page-->>User: RedirectToPage("Index")
		end
	end
```

Source file: [`employee-creation.mmd`](employee-creation.mmd).

## Payroll Razor Pages reporting flow

1. `/Reports/Payroll` submits a GET form with an optional `employeeId` query value. Source: [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml).
2. `PayrollModel.OnGet(int? employeeId)` always obtains the employee list from `EmployeeService.GetEmployees()` for the selector and stores the query value in `EmployeeId`. Source: [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs), `PayrollModel.OnGet()`.
3. Without an ID, the handler skips lookup and calculation. With an ID, it calls `EmployeeService.GetEmployee(id)`. Source: [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs), `PayrollModel.OnGet()`.
4. A missing employee leaves `Payroll` unset; the page renders its no-data branch because `EmployeeId` has a value. Sources: [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs) and [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml).
5. A found employee is passed to `PayrollService.CalculatePayroll()`, which uses the employee salary as base salary, calculates a 10% bonus and 20% tax, and returns a `Payroll`. Source: [`Services/PayrollService.cs`](../Services/PayrollService.cs), `PayrollService.CalculatePayroll()`.
6. The page displays employee ID, base salary, bonus, tax, and `NetSalary`. Sources: [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml) and [`Models/Payroll.cs`](../Models/Payroll.cs).

```mermaid
flowchart TD
	Request[GET /Reports/Payroll\noptional employeeId]
	OnGet[PayrollModel.OnGet]
	Employees[EmployeeService.GetEmployees]
	RenderSelector[Render employee selector]
	HasId{employeeId supplied?}
	Lookup[EmployeeService.GetEmployee]
	Found{Employee found?}
	Calculate[PayrollService.CalculatePayroll]
	Formula[BaseSalary = Salary\nBonus = Salary * 0.10\nTax = Salary * 0.20]
	Report[Render payroll values and NetSalary]
	NoData[Render no payroll data message]

	Request --> OnGet
	OnGet --> Employees
	Employees --> RenderSelector
	OnGet --> HasId
	HasId -->|No| RenderSelector
	HasId -->|Yes| Lookup
	Lookup --> Found
	Found -->|No| NoData
	Found -->|Yes| Calculate
	Calculate --> Formula
	Formula --> Report
```

Source file: [`payroll-reporting-flow.mmd`](payroll-reporting-flow.mmd).

## Request pipeline

`Program.cs` configures middleware in this order: a non-development branch for exception handling and HSTS, HTTPS redirection, static files, routing, authorization, Razor Pages endpoint mapping, and application execution. `AddControllers()` registers controller services, but there is no `MapControllers()` endpoint convention. Source: [`Program.cs`](../Program.cs).

```mermaid
flowchart TD
	Start[Incoming HTTP request]
	Environment{Environment is Development?}
	ExceptionHandler[UseExceptionHandler /Error]
	Hsts[UseHsts]
	Https[UseHttpsRedirection]
	Static[UseStaticFiles]
	Routing[UseRouting]
	Authorization[UseAuthorization]
	Razor[MapRazorPages]
	Endpoint{Matching Razor Page endpoint?}
	Page[Execute Razor Page]
	Unmatched[No mapped endpoint handles request]
	Controllers[Controller actions declared and AddControllers registered]
	Missing[MapControllers is absent]

	Start --> Environment
	Environment -->|No| ExceptionHandler
	ExceptionHandler --> Hsts
	Hsts --> Https
	Environment -->|Yes| Https
	Https --> Static
	Static --> Routing
	Routing --> Authorization
	Authorization --> Razor
	Razor --> Endpoint
	Endpoint -->|Yes| Page
	Endpoint -->|No| Unmatched

	Controllers -.-> Missing
	Missing -. prevents controller endpoint mapping .-> Unmatched

	classDef finding fill:#fff4e5,stroke:#d97706,stroke-dasharray:5 5
	class Missing,Controllers finding
```

Source file: [`request-pipeline.mmd`](request-pipeline.mmd).

## Findings

### Confirmed behavior

- The solution contains one ASP.NET Core Web project targeting `net9.0`. Sources: [`HRManagement.sln`](../HRManagement.sln) and [`HRManagement.csproj`](../HRManagement.csproj).
- Razor Pages and controllers are added to the service collection, while only Razor Pages are mapped as endpoints. Source: [`Program.cs`](../Program.cs).
- `EmployeeService`, `PayrollService`, and `TimeTrackingService` are concrete singleton registrations. Source: [`Program.cs`](../Program.cs).
- `EmployeeService` loads `Data/employees.json` in its constructor, keeps the resulting list in memory, and rewrites the complete file after add, update, and delete operations. Source: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs).
- `TimeTrackingService` loads `Data/timeEntries.json` in its constructor, keeps the resulting list in memory, and rewrites the complete file when a time entry is added. Source: [`Services/TimeTrackingService.cs`](../Services/TimeTrackingService.cs).
- Employee creation assigns `employees.Count + 1` as the new ID. Source: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), `EmployeeService.AddEmployee()`.
- Payroll calculation uses base salary from `Employee.Salary`, a 10% bonus, a 20% tax, and `BaseSalary + Bonus - Tax` for net salary. Sources: [`Services/PayrollService.cs`](../Services/PayrollService.cs) and [`Models/Payroll.cs`](../Models/Payroll.cs).
- The payroll Razor Page has explicit branches for no selected employee, a selected but unknown employee, and a calculated payroll. Sources: [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs) and [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml).

### Suspected defects

These items are source-supported risks or inconsistencies, but expected behavior has not been confirmed by tests or product requirements.

- **Controller endpoints may be unreachable.** `AddControllers()` and attribute-routed controllers are present, but `Program.cs` has no `MapControllers()` call. Sources: [`Program.cs`](../Program.cs), [`Controllers/EmployeeController.cs`](../Controllers/EmployeeController.cs), and [`Controllers/ReportController.cs`](../Controllers/ReportController.cs).
- **Employee IDs may collide after deletion.** `AddEmployee()` uses `employees.Count + 1`, which does not guarantee a value greater than every existing ID. Source: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), `EmployeeService.AddEmployee()`.
- **Client and server validation may not express the same rules.** The creation form marks all fields `required`, while `Employee` declares no explicit validation attributes; `CreateModel.OnPost()` relies on `ModelState.IsValid`. Sources: [`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml), [`Models/Employee.cs`](../Models/Employee.cs), and [`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs).
- **JSON deserialization may yield null lists despite non-null fields.** Both services assign the result of `JsonConvert.DeserializeObject<List<T>>()` directly to list fields and do not handle a null result. Sources: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs) and [`Services/TimeTrackingService.cs`](../Services/TimeTrackingService.cs).
- **Concurrent mutations may race or overwrite persisted state.** Mutable lists belong to singleton services, and persistence uses synchronous whole-file writes without visible synchronization. Sources: [`Program.cs`](../Program.cs), [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), and [`Services/TimeTrackingService.cs`](../Services/TimeTrackingService.cs).
- **The employee API update route and payload IDs may diverge.** `EmployeeController.UpdateEmployee(int id, Employee updatedEmployee)` verifies existence using the route `id` but passes the payload object unchanged to `EmployeeService.UpdateEmployee()`, which searches by `updatedEmployee.Id`. Sources: [`Controllers/EmployeeController.cs`](../Controllers/EmployeeController.cs), `UpdateEmployee()`, and [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), `UpdateEmployee()`.

### Open questions

- Are the attribute-routed controllers intended to be public endpoints, or are Razor Pages the only supported entry points? Evidence prompting the question: [`Program.cs`](../Program.cs), [`Controllers/EmployeeController.cs`](../Controllers/EmployeeController.cs), and [`Controllers/ReportController.cs`](../Controllers/ReportController.cs).
- What uniqueness and reuse policy should employee IDs follow after records are deleted? Evidence prompting the question: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs), `AddEmployee()` and `DeleteEmployee()`.
- Which employee fields are required on the server, and what salary range or precision is valid? Evidence prompting the question: [`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml) and [`Models/Employee.cs`](../Models/Employee.cs).
- Is JSON persistence expected to support concurrent requests, multiple application instances, or failure recovery during writes? Evidence prompting the question: [`Services/EmployeeService.cs`](../Services/EmployeeService.cs) and [`Services/TimeTrackingService.cs`](../Services/TimeTrackingService.cs).
- Should `Payroll.EmployeeId` and `TimeEntry.EmployeeId` remain scalar references, or should the domain expose explicit employee relationships? Evidence prompting the question: [`Models/Payroll.cs`](../Models/Payroll.cs) and [`Models/TimeEntry.cs`](../Models/TimeEntry.cs).
- Should a payroll request for an unknown employee produce the current in-page no-data message, an HTTP not-found result, or another outcome? Evidence prompting the question: [`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs), [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml), and the contrasting API behavior in [`Controllers/ReportController.cs`](../Controllers/ReportController.cs).

## Rendering

GitHub-compatible Markdown renderers can display the embedded `mermaid` blocks directly. The `.mmd` files contain the same diagram definitions for Mermaid CLI, editor extensions, or reuse by other documentation tooling.
