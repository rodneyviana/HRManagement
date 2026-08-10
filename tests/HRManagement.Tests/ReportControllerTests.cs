using HRManagement.Controllers;
using HRManagement.Data;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace HRManagement.Tests;

public sealed class ReportControllerTests : IDisposable
{
    private readonly SqliteDbFixture fixture = new();

    [Fact]
    public void GetPayrollReport_ReturnsCalculatedPayrollForExistingEmployee()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1, 1000m));
        using HrDbContext context = fixture.CreateContext();
        ReportController controller = CreateController(context);

        var result = Assert.IsType<OkObjectResult>(controller.GetPayrollReport(1));
        Payroll payroll = Assert.IsType<Payroll>(result.Value);

        Assert.Equal(1000m, payroll.BaseSalary);
        Assert.Equal(100m, payroll.Bonus);
        Assert.Equal(200m, payroll.Tax);
        Assert.Equal(900m, payroll.NetSalary);
    }

    [Fact]
    public void GetPayrollReport_ReturnsNotFoundForMissingEmployee()
    {
        using HrDbContext context = fixture.CreateContext();
        ReportController controller = CreateController(context);

        Assert.IsType<NotFoundResult>(controller.GetPayrollReport(999));
    }

    [Fact]
    public void GetTimeTrackingReport_ReturnsOnlyMatchingEntries()
    {
        fixture.Seed(
            new[] { SqliteDbFixture.NewEmployee(1), SqliteDbFixture.NewEmployee(2) },
            new[]
            {
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 1, 1), HoursWorked = 8m },
                new TimeEntry { EmployeeId = 2, WorkDate = new DateOnly(2024, 1, 1), HoursWorked = 7m }
            });

        using HrDbContext context = fixture.CreateContext();
        ReportController controller = CreateController(context);

        var result = Assert.IsType<OkObjectResult>(controller.GetTimeTrackingReport(1));
        List<TimeEntry> entries = Assert.IsType<List<TimeEntry>>(result.Value);

        Assert.Single(entries);
        Assert.Equal(new DateOnly(2024, 1, 1), entries[0].WorkDate);
        Assert.Equal(8m, entries[0].HoursWorked);
    }

    [Fact]
    public void GetTimeTrackingReport_ReturnsEntriesOrderedByWorkDate()
    {
        fixture.Seed(
            new[] { SqliteDbFixture.NewEmployee(1) },
            new[]
            {
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 3, 1), HoursWorked = 8m },
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 1, 1), HoursWorked = 6m },
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 2, 1), HoursWorked = 7m }
            });

        using HrDbContext context = fixture.CreateContext();
        ReportController controller = CreateController(context);

        var result = Assert.IsType<OkObjectResult>(controller.GetTimeTrackingReport(1));
        List<TimeEntry> entries = Assert.IsType<List<TimeEntry>>(result.Value);

        Assert.Equal(
            new[] { new DateOnly(2024, 1, 1), new DateOnly(2024, 2, 1), new DateOnly(2024, 3, 1) },
            entries.Select(e => e.WorkDate));
    }

    [Fact]
    public void GetTimeTrackingReport_PreservesFractionalHours()
    {
        fixture.Seed(
            new[] { SqliteDbFixture.NewEmployee(1) },
            new[]
            {
                new TimeEntry { EmployeeId = 1, WorkDate = new DateOnly(2024, 1, 1), HoursWorked = 7.25m }
            });

        using HrDbContext context = fixture.CreateContext();
        ReportController controller = CreateController(context);

        var result = Assert.IsType<OkObjectResult>(controller.GetTimeTrackingReport(1));
        List<TimeEntry> entries = Assert.IsType<List<TimeEntry>>(result.Value);

        Assert.Equal(7.25m, entries[0].HoursWorked);
    }

    [Fact]
    public void GetTimeTrackingReport_ReturnsOkWithEmptyListForUnknownEmployee()
    {
        using HrDbContext context = fixture.CreateContext();
        ReportController controller = CreateController(context);

        var result = Assert.IsType<OkObjectResult>(controller.GetTimeTrackingReport(999));

        Assert.Empty(Assert.IsType<List<TimeEntry>>(result.Value));
    }

    private ReportController CreateController(HrDbContext context)
    {
        return new ReportController(
            fixture.CreateEmployeeService(context),
            new PayrollService(),
            fixture.CreateTimeTrackingService(context));
    }

    public void Dispose()
    {
        fixture.Dispose();
    }
}
