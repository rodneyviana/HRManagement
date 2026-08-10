# HRManagement Architecture

## Scope

This document describes the architecture implemented by the current source tree. Statements are linked to the files and methods that establish them. The diagrams embedded below are also available as standalone Mermaid sources in [`docs/diagrams`](diagrams/).

## Application overview

`HRManagement` is a .NET 9 web project with nullable reference types and implicit usings enabled ([`HRManagement.csproj`](../HRManagement.csproj)). Its executable entry point is the top-level application bootstrap in [`Program.cs`](../Program.cs).

The application contains two presentation surfaces:

- Razor Pages under [`Pages`](../Pages), registered with `AddRazorPages()` and exposed with `MapRazorPages()` ([`Program.cs`](../Program.cs)).
- Attribute-routed API controllers under [`Controllers`](../Controllers), registered with `AddControllers()` ([`Program.cs`](../Program.cs), [`EmployeeController`](../Controllers/EmployeeController.cs), [`ReportController`](../Controllers/ReportController.cs)). The current bootstrap does not call `MapControllers()`, so the controller routes are not mapped by the endpoint configuration shown in `Program.cs`.

Both surfaces depend directly on concrete services. Employee and time-entry state is loaded from JSON into service-owned lists, while payroll values are calculated on demand ([`EmployeeService`](../Services/EmployeeService.cs), [`TimeTrackingService`](../Services/TimeTrackingService.cs), [`PayrollService`](../Services/PayrollService.cs)).

## High-level architecture

Standalone source: [`high-level-architecture.mmd`](diagrams/high-level-architecture.mmd)

```mermaid
flowchart LR
    Browser[Browser]
    Razor["Razor Pages<br/>Pages/*.cshtml + *.cshtml.cs"]
    Api["API controllers<br/>Controllers/*.cs"]
    EmployeeSvc[EmployeeService]
    PayrollSvc[PayrollService]
    TimeSvc[TimeTrackingService]
    EmployeeJson[(Data/employees.json)]
    TimeJson[(Data/timeEntries.json)]

    Browser -->|Mapped by MapRazorPages| Razor
    Browser -.->|Declared routes; MapControllers absent| Api
    Razor --> EmployeeSvc
    Razor --> PayrollSvc
    Razor --> TimeSvc
    Api --> EmployeeSvc
    Api --> PayrollSvc
    Api --> TimeSvc
    EmployeeSvc <--> EmployeeJson
    TimeSvc <--> TimeJson
```

Evidence: endpoint and service registration are in [`Program.cs`](../Program.cs); UI dependencies are in [`Pages/Employees`](../Pages/Employees) and [`Pages/Reports`](../Pages/Reports); controller dependencies are in [`Controllers`](../Controllers); file I/O is in [`EmployeeService.LoadEmployeesFromFile()` / `SaveEmployeesToFile()`](../Services/EmployeeService.cs) and [`TimeTrackingService.LoadTimeEntriesFromFile()` / `SaveTimeEntriesToFile()`](../Services/TimeTrackingService.cs).

## Components

### Entry point and request configuration

[`Program.cs`](../Program.cs) builds the application, registers Razor Pages and controllers, registers all three services as singletons, configures middleware, maps Razor Pages, and starts the host. In non-development environments it adds `/Error` exception handling and HSTS before the common middleware pipeline.

### Razor Pages UI

The shared layout and navigation are defined by [`Pages/Shared/_Layout.cshtml`](../Pages/Shared/_Layout.cshtml), and [`Pages/_ViewStart.cshtml`](../Pages/_ViewStart.cshtml) selects that layout.

Employee CRUD is implemented by page pairs under [`Pages/Employees`](../Pages/Employees):

- `IndexModel.OnGet()` lists employees through `EmployeeService.GetEmployees()` ([`Pages/Employees/Index.cshtml.cs`](../Pages/Employees/Index.cshtml.cs)).
- `CreateModel.OnPost()` validates model state and calls `EmployeeService.AddEmployee()` ([`Pages/Employees/Create.cshtml.cs`](../Pages/Employees/Create.cshtml.cs)).
- `EditModel.OnGet()` and `OnPost()` load and update an employee ([`Pages/Employees/Edit.cshtml.cs`](../Pages/Employees/Edit.cshtml.cs)).
- `DetailsModel.OnGet()` loads one employee or returns `NotFound()` ([`Pages/Employees/Details.cshtml.cs`](../Pages/Employees/Details.cshtml.cs)).
- `DeleteModel.OnGet()` loads the employee, and `OnPost()` deletes it ([`Pages/Employees/Delete.cshtml.cs`](../Pages/Employees/Delete.cshtml.cs)).

Reporting pages are under [`Pages/Reports`](../Pages/Reports):

- `PayrollModel.OnGet()` loads the employee list and, when an employee is found, calls `PayrollService.CalculatePayroll()` ([`Pages/Reports/Payroll.cshtml.cs`](../Pages/Reports/Payroll.cshtml.cs)).
- `TimeTrackingModel.OnGet()` calls `TimeTrackingService.GetTimeEntries()` when an employee ID is supplied ([`Pages/Reports/TimeTracking.cshtml.cs`](../Pages/Reports/TimeTracking.cshtml.cs)).

### API controllers

[`EmployeeController`](../Controllers/EmployeeController.cs) declares GET, POST, PUT, and DELETE operations under `api/Employee`. [`ReportController`](../Controllers/ReportController.cs) declares payroll and time-report GET operations under `api/Report`. These are declared controller routes, but [`Program.cs`](../Program.cs) currently maps only Razor Pages.

### Services and persistence

- [`EmployeeService`](../Services/EmployeeService.cs) loads `Data/employees.json` in its constructor, performs in-memory CRUD, and rewrites the complete JSON file after add, update, or delete operations.
- [`TimeTrackingService`](../Services/TimeTrackingService.cs) loads `Data/timeEntries.json` in its constructor, filters entries in memory, and rewrites the complete file after `AddTimeEntry()`.
- [`PayrollService.CalculatePayroll()`](../Services/PayrollService.cs) derives payroll from an `Employee` without persistence. It sets the bonus to 10% and tax to 20% of base salary.
- JSON serialization is performed with `Newtonsoft.Json`, referenced by [`HRManagement.csproj`](../HRManagement.csproj).

The current data files are [`Data/employees.json`](../Data/employees.json) and [`Data/timeEntries.json`](../Data/timeEntries.json). Both persistence services resolve these paths from `Directory.GetCurrentDirectory()`.

## Domain model

Standalone source: [`domain-model.mmd`](diagrams/domain-model.mmd)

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

    Employee ..> Payroll : input to CalculatePayroll
    Employee "1" .. "0..*" TimeEntry : associated by EmployeeId
```

Evidence: properties are defined by [`Employee`](../Models/Employee.cs), [`Payroll`](../Models/Payroll.cs), and [`TimeEntry`](../Models/TimeEntry.cs). `PayrollService.CalculatePayroll(Employee)` establishes the employee-to-payroll dependency ([`Services/PayrollService.cs`](../Services/PayrollService.cs)). The time-entry association is an ID-based lookup in `TimeTrackingService.GetTimeEntries(employeeId)`, not an object navigation property ([`Services/TimeTrackingService.cs`](../Services/TimeTrackingService.cs)).

## Dependency injection relationships

Standalone source: [`dependency-injection.mmd`](diagrams/dependency-injection.mmd)

```mermaid
flowchart TD
    DI["ASP.NET Core DI<br/>Program.cs"]
    ES["EmployeeService<br/>Singleton"]
    PS["PayrollService<br/>Singleton"]
    TS["TimeTrackingService<br/>Singleton"]
    EmployeePages[Employee page models]
    PayrollPage[PayrollModel]
    TimePage[TimeTrackingModel]
    EmployeeApi[EmployeeController]
    ReportApi[ReportController]

    DI --> ES
    DI --> PS
    DI --> TS
    ES --> EmployeePages
    ES --> PayrollPage
    ES --> TimePage
    ES --> EmployeeApi
    ES --> ReportApi
    PS --> PayrollPage
    PS --> ReportApi
    TS --> TimePage
    TS --> ReportApi
```

Evidence: lifetimes are configured in [`Program.cs`](../Program.cs). Constructor dependencies are declared in [`Pages/Employees/*.cshtml.cs`](../Pages/Employees), [`PayrollModel`](../Pages/Reports/Payroll.cshtml.cs), [`TimeTrackingModel`](../Pages/Reports/TimeTracking.cshtml.cs), [`EmployeeController`](../Controllers/EmployeeController.cs), and [`ReportController`](../Controllers/ReportController.cs).

## Employee creation sequence

Standalone source: [`employee-creation-sequence.mmd`](diagrams/employee-creation-sequence.mmd)

```mermaid
sequenceDiagram
    actor User
    participant Page as Create.cshtml
    participant Model as CreateModel.OnPost()
    participant Service as EmployeeService
    participant File as Data/employees.json

    User->>Page: POST /Employees/Create
    Page->>Model: Bind Employee
    Model->>Model: Check ModelState.IsValid
    alt Invalid model state
        Model-->>User: Return Page()
    else Valid model state
        Model->>Service: AddEmployee(Employee)
        Service->>Service: Id = employees.Count + 1
        Service->>Service: Add to in-memory list
        Service->>File: Serialize list and WriteAllText
        Model-->>User: RedirectToPage("Index")
    end
```

Evidence: the form is in [`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml), request handling is in [`CreateModel.OnPost()`](../Pages/Employees/Create.cshtml.cs), and ID assignment plus persistence are in [`EmployeeService.AddEmployee()` and `SaveEmployeesToFile()`](../Services/EmployeeService.cs).

## Payroll reporting sequence

Standalone source: [`payroll-reporting-sequence.mmd`](diagrams/payroll-reporting-sequence.mmd)

```mermaid
sequenceDiagram
    actor User
    participant Page as PayrollModel.OnGet()
    participant Employees as EmployeeService
    participant Payroll as PayrollService
    participant View as Payroll.cshtml

    User->>Page: GET /Reports/Payroll?employeeId={id}
    Page->>Employees: GetEmployees()
    Employees-->>Page: Employee list
    alt employeeId supplied
        Page->>Employees: GetEmployee(employeeId)
        alt Employee found
            Employees-->>Page: Employee
            Page->>Payroll: CalculatePayroll(Employee)
            Payroll-->>Page: Payroll
            Page->>View: Render calculated result
        else Employee not found
            Employees-->>Page: null
            Page->>View: Render no-payroll message
        end
    else No employeeId
        Page->>View: Render employee selection
    end
    View-->>User: HTML response
```

Evidence: the handler and its branches are in [`PayrollModel.OnGet()`](../Pages/Reports/Payroll.cshtml.cs), lookup is in [`EmployeeService.GetEmployee()`](../Services/EmployeeService.cs), calculation is in [`PayrollService.CalculatePayroll()`](../Services/PayrollService.cs), and rendering is in [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml).

The API declares a similar flow in `ReportController.GetPayrollReport()`, including a `NotFound()` branch ([`Controllers/ReportController.cs`](../Controllers/ReportController.cs)); it is not included as the primary sequence because controller endpoints are not mapped in [`Program.cs`](../Program.cs).

## ASP.NET Core request pipeline

Standalone source: [`request-pipeline.mmd`](diagrams/request-pipeline.mmd)

```mermaid
flowchart TD
    Request[HTTP request]
    Env{Non-development?}
    Error[UseExceptionHandler /Error]
    Hsts[UseHsts]
    Https[UseHttpsRedirection]
    Static[UseStaticFiles]
    Routing[UseRouting]
    Authz[UseAuthorization]
    Razor[MapRazorPages]
    ControllerGap["Controller routes not mapped<br/>MapControllers absent"]
    Response[HTTP response]

    Request --> Env
    Env -->|Yes| Error --> Hsts --> Https
    Env -->|No| Https
    Https --> Static --> Routing --> Authz --> Razor --> Response
    Routing -.-> ControllerGap
```

Evidence: middleware order and endpoint mapping are defined in [`Program.cs`](../Program.cs). `UseAuthorization()` is configured there, but no authentication or authorization service registration is present in that file.

## Findings

### Confirmed behavior

- The project targets .NET 9 and references `Newtonsoft.Json` ([`HRManagement.csproj`](../HRManagement.csproj)).
- Razor Pages are registered and mapped; controllers are registered but not mapped ([`Program.cs`](../Program.cs)).
- `EmployeeService`, `PayrollService`, and `TimeTrackingService` have singleton lifetimes ([`Program.cs`](../Program.cs)).
- Employee writes and time-entry additions synchronously rewrite complete JSON files ([`EmployeeService`](../Services/EmployeeService.cs), [`TimeTrackingService`](../Services/TimeTrackingService.cs)).
- Employee IDs are assigned as `employees.Count + 1` ([`EmployeeService.AddEmployee()`](../Services/EmployeeService.cs)).
- Payroll uses a 10% bonus and 20% tax, and `NetSalary` is base plus bonus minus tax ([`PayrollService`](../Services/PayrollService.cs), [`Payroll`](../Models/Payroll.cs)).
- When a supplied employee ID is not found, the payroll page model leaves `Payroll` unset and the Razor view displays a no-payroll message; the API controller instead declares a `NotFound()` response for that case ([`PayrollModel.OnGet()`](../Pages/Reports/Payroll.cshtml.cs), [`Pages/Reports/Payroll.cshtml`](../Pages/Reports/Payroll.cshtml), [`ReportController.GetPayrollReport()`](../Controllers/ReportController.cs)).

### Suspected defects

These are source-based risks, not claims that a failure has been reproduced.

- Controller routes may be unintentionally unavailable because `AddControllers()` is present but `MapControllers()` is absent ([`Program.cs`](../Program.cs)).
- `employees.Count + 1` can produce an existing ID when stored IDs are non-contiguous or duplicated ([`EmployeeService.AddEmployee()`](../Services/EmployeeService.cs), [`Data/employees.json`](../Data/employees.json)).
- Singleton services mutate ordinary `List<T>` instances and rewrite shared files without synchronization, which may allow concurrent requests to interfere ([`Program.cs`](../Program.cs), [`EmployeeService`](../Services/EmployeeService.cs), [`TimeTrackingService`](../Services/TimeTrackingService.cs)).
- Persistence assumes the `Data` directory exists and is writable; neither save method creates the directory or handles write failures ([`EmployeeService.SaveEmployeesToFile()`](../Services/EmployeeService.cs), [`TimeTrackingService.SaveTimeEntriesToFile()`](../Services/TimeTrackingService.cs)).
- `JsonConvert.DeserializeObject<List<T>>()` can return `null`, but the resulting fields are subsequently used without a null fallback when a file exists ([`EmployeeService.LoadEmployeesFromFile()`](../Services/EmployeeService.cs), [`TimeTrackingService.LoadTimeEntriesFromFile()`](../Services/TimeTrackingService.cs)).
- The create form marks fields as required in HTML, but `Employee` declares no explicit validation attributes for names, position, or salary constraints ([`Pages/Employees/Create.cshtml`](../Pages/Employees/Create.cshtml), [`Models/Employee.cs`](../Models/Employee.cs)).

### Unresolved questions

The current source does not establish:

- Whether API controller routes are intentionally disabled or `MapControllers()` was omitted accidentally ([`Program.cs`](../Program.cs), [`Controllers`](../Controllers)).
- Whether employee IDs must remain unique and monotonic after deletions ([`EmployeeService`](../Services/EmployeeService.cs)).
- Which salary ranges and employee-field rules are required ([`Employee`](../Models/Employee.cs), [`CreateModel`](../Pages/Employees/Create.cshtml.cs)).
- Whether an unknown employee in the payroll Razor Page should produce a message, an empty result, or `NotFound()` ([`PayrollModel`](../Pages/Reports/Payroll.cshtml.cs)).
- Whether singleton, JSON-file persistence is intended for concurrent or production use ([`Program.cs`](../Program.cs), [`Services`](../Services)).
- Whether authentication and authorization are required; `UseAuthorization()` is present, but no policy, authentication setup, or authorization attributes appear in the examined bootstrap, pages, or controllers ([`Program.cs`](../Program.cs), [`Pages`](../Pages), [`Controllers`](../Controllers)).
