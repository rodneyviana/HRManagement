using HRManagement.Data;
using HRManagement.Pages.Employees;
using HRManagement.Pages.Reports;
using HRManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Xunit;

namespace HRManagement.Tests;

public sealed class RazorPageModelTests : IDisposable
{
    private readonly SqliteDbFixture fixture = new();

    [Fact]
    public void Create_OnPostWithInvalidModelState_ReturnsPageWithoutPersisting()
    {
        using HrDbContext context = fixture.CreateContext();
        EmployeeService service = fixture.CreateEmployeeService(context);
        var pageModel = new CreateModel(service);
        pageModel.ModelState.AddModelError("Employee.FirstName", "Required");

        IActionResult result = pageModel.OnPost();

        Assert.IsType<PageResult>(result);
        Assert.Empty(service.GetEmployees());
    }

    [Fact]
    public void Create_OnPostWithValidModel_RedirectsAndPersists()
    {
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new CreateModel(fixture.CreateEmployeeService(context))
        {
            Employee = SqliteDbFixture.NewEmployee()
        };

        var result = Assert.IsType<RedirectToPageResult>(pageModel.OnPost());

        Assert.Equal("Index", result.PageName);

        using HrDbContext verification = fixture.CreateContext();
        Assert.NotNull(verification.Employees.Find(1));
    }

    [Fact]
    public void Index_OnGetLoadsAllEmployees()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1), SqliteDbFixture.NewEmployee(2));
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new IndexModel(fixture.CreateEmployeeService(context));

        pageModel.OnGet();

        Assert.Equal(2, pageModel.Employees.Count);
    }

    [Fact]
    public void Details_OnGetReturnsNotFoundForUnknownId()
    {
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new DetailsModel(fixture.CreateEmployeeService(context));

        Assert.IsType<NotFoundResult>(pageModel.OnGet(999));
    }

    [Fact]
    public void Details_OnGetReturnsPageForKnownId()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new DetailsModel(fixture.CreateEmployeeService(context));

        Assert.IsType<PageResult>(pageModel.OnGet(1));
        Assert.Equal(1, pageModel.Employee.Id);
    }

    [Fact]
    public void Edit_OnGetReturnsNotFoundForUnknownId()
    {
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new EditModel(fixture.CreateEmployeeService(context));

        Assert.IsType<NotFoundResult>(pageModel.OnGet(999));
    }

    [Fact]
    public void Edit_OnPostWithInvalidModelState_ReturnsPageWithoutUpdating()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        EmployeeService service = fixture.CreateEmployeeService(context);
        var pageModel = new EditModel(service)
        {
            Employee = SqliteDbFixture.NewEmployee(1)
        };
        pageModel.Employee.FirstName = "Changed";
        pageModel.ModelState.AddModelError("Employee.FirstName", "Invalid");

        IActionResult result = pageModel.OnPost();

        Assert.IsType<PageResult>(result);

        using HrDbContext verification = fixture.CreateContext();
        Assert.Equal("Test", verification.Employees.Find(1)!.FirstName);
    }

    [Fact]
    public void Delete_OnPostRemovesEmployeeAndRedirects()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new DeleteModel(fixture.CreateEmployeeService(context)) { Id = 1 };

        var result = Assert.IsType<RedirectToPageResult>(pageModel.OnPost());

        Assert.Equal("Index", result.PageName);

        using HrDbContext verification = fixture.CreateContext();
        Assert.Null(verification.Employees.Find(1));
    }

    [Fact]
    public void TimeTracking_OnGetLoadsEntriesForSelectedEmployee()
    {
        fixture.Seed(
            new[] { SqliteDbFixture.NewEmployee(1) },
            new[]
            {
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 1, 1), HoursWorked = 8m }
            });

        using HrDbContext context = fixture.CreateContext();
        var pageModel = new TimeTrackingModel(fixture.CreateTimeTrackingService(context));

        pageModel.OnGet(1);

        Assert.NotNull(pageModel.TimeEntries);
        Assert.Single(pageModel.TimeEntries!);
    }

    [Fact]
    public void Payroll_OnGetWithoutSelection_LoadsEmployeesAndLeavesPayrollNull()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new PayrollModel(new PayrollService(), fixture.CreateEmployeeService(context));

        pageModel.OnGet(null);

        Assert.Single(pageModel.Employees);
        Assert.Null(pageModel.EmployeeId);
        Assert.Null(pageModel.Payroll);
    }

    public void Dispose()
    {
        fixture.Dispose();
    }
}
