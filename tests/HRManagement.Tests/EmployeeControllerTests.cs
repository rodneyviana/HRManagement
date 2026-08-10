using HRManagement.Controllers;
using HRManagement.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace HRManagement.Tests;

public sealed class EmployeeControllerTests : IDisposable
{
    private readonly SqliteDbFixture fixture = new();

    [Fact]
    public void GetEmployees_ReturnsOkWithEmployees()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        var result = Assert.IsType<OkObjectResult>(controller.GetEmployees());
        var employees = Assert.IsType<List<Employee>>(result.Value);

        Assert.Single(employees);
        Assert.Equal(1, employees[0].Id);
    }

    [Fact]
    public void GetEmployees_ReturnsOkWithEmptyListWhenNoEmployeesExist()
    {
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        var result = Assert.IsType<OkObjectResult>(controller.GetEmployees());
        var employees = Assert.IsType<List<Employee>>(result.Value);

        Assert.Empty(employees);
    }

    [Fact]
    public void GetEmployees_OrdersByLastNameThenFirstName()
    {
        var first = SqliteDbFixture.NewEmployee(1);
        first.LastName = "Zulu";
        first.FirstName = "Aaron";
        var second = SqliteDbFixture.NewEmployee(2);
        second.LastName = "Alpha";
        second.FirstName = "Zoe";
        fixture.Seed(first, second);

        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        var result = Assert.IsType<OkObjectResult>(controller.GetEmployees());
        var employees = Assert.IsType<List<Employee>>(result.Value);

        Assert.Equal("Alpha", employees[0].LastName);
        Assert.Equal("Zulu", employees[1].LastName);
    }

    [Fact]
    public void GetEmployee_ReturnsOkForMatchAndNotFoundForMissingId()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        var found = Assert.IsType<OkObjectResult>(controller.GetEmployee(1));

        Assert.Equal(1, Assert.IsType<Employee>(found.Value).Id);
        Assert.IsType<NotFoundResult>(controller.GetEmployee(999));
    }

    [Fact]
    public void CreateEmployee_ReturnsCreatedAndPersistsEmployee()
    {
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));
        Employee employee = SqliteDbFixture.NewEmployee();

        var result = Assert.IsType<CreatedAtActionResult>(controller.CreateEmployee(employee));

        Assert.Equal(StatusCodes.Status201Created, result.StatusCode);
        Assert.Equal(nameof(EmployeeController.GetEmployee), result.ActionName);
        Assert.Equal(1, result.RouteValues!["id"]);
        Assert.Same(employee, result.Value);
        Assert.Equal(1, employee.Id);

        using HrDbContext verification = fixture.CreateContext();
        Assert.NotNull(verification.Employees.Find(1));
    }

    [Fact]
    public void CreateEmployee_StampsCreatedUtc()
    {
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        controller.CreateEmployee(SqliteDbFixture.NewEmployee());

        using HrDbContext verification = fixture.CreateContext();
        Employee persisted = verification.Employees.Single();
        Assert.NotEqual(default, persisted.CreatedUtc);
        Assert.Null(persisted.ModifiedUtc);
    }

    [Fact]
    public void UpdateEmployee_ReturnsNoContentAndPersistsChanges()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));
        var updated = new Employee
        {
            Id = 1,
            FirstName = "Updated",
            LastName = "Person",
            Position = "Manager",
            Salary = 70000m
        };

        Assert.IsType<NoContentResult>(controller.UpdateEmployee(1, updated));

        using HrDbContext verification = fixture.CreateContext();
        Employee? persisted = verification.Employees.Find(1);
        Assert.NotNull(persisted);
        Assert.Equal("Updated", persisted!.FirstName);
        Assert.Equal("Person", persisted.LastName);
        Assert.Equal("Manager", persisted.Position);
        Assert.Equal(70000m, persisted.Salary);
        Assert.NotNull(persisted.ModifiedUtc);
    }

    [Fact]
    public void UpdateEmployee_ReturnsNotFoundForMissingId()
    {
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        IActionResult result = controller.UpdateEmployee(999, SqliteDbFixture.NewEmployee(999));

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void DeleteEmployee_ReturnsNoContentAndPersistsRemoval()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1), SqliteDbFixture.NewEmployee(2));
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        Assert.IsType<NoContentResult>(controller.DeleteEmployee(1));

        using HrDbContext verification = fixture.CreateContext();
        Assert.Null(verification.Employees.Find(1));
        Assert.NotNull(verification.Employees.Find(2));
    }

    [Fact]
    public void DeleteEmployee_CascadesToTimeEntries()
    {
        fixture.Seed(
            new[] { SqliteDbFixture.NewEmployee(1) },
            new[]
            {
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 1, 1), HoursWorked = 8m }
            });

        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        Assert.IsType<NoContentResult>(controller.DeleteEmployee(1));

        using HrDbContext verification = fixture.CreateContext();
        Assert.Empty(verification.TimeEntries);
    }

    [Fact]
    public void DeleteEmployee_ReturnsNotFoundForMissingId()
    {
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));

        Assert.IsType<NotFoundResult>(controller.DeleteEmployee(999));
    }

    [Fact]
    public void CreateEmployee_ReturnsBadRequestWhenSalaryViolatesCheckConstraint()
    {
        using HrDbContext context = fixture.CreateContext();
        var controller = new EmployeeController(fixture.CreateEmployeeService(context));
        Employee employee = SqliteDbFixture.NewEmployee(salary: 0m);

        IActionResult result = controller.CreateEmployee(employee);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    public void Dispose()
    {
        fixture.Dispose();
    }
}
