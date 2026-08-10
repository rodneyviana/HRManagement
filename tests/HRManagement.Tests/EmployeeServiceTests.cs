using HRManagement.Data;
using HRManagement.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace HRManagement.Tests;

public sealed class EmployeeServiceTests : IDisposable
{
    private readonly SqliteDbFixture fixture = new();

    [Fact]
    public void AddEmployee_OnEmptyDatabase_StartsAtOneAndContinuesSequence()
    {
        using (HrDbContext context = fixture.CreateContext())
        {
            EmployeeService service = fixture.CreateEmployeeService(context);
            Employee first = SqliteDbFixture.NewEmployee();
            service.AddEmployee(first);
            Assert.Equal(1, first.Id);
        }

        using (HrDbContext context = fixture.CreateContext())
        {
            EmployeeService service = fixture.CreateEmployeeService(context);
            Employee second = SqliteDbFixture.NewEmployee();
            service.AddEmployee(second);
            Assert.Equal(2, second.Id);
            Assert.Equal(2, service.GetEmployees().Count);
        }
    }

    [Fact]
    public void DeleteThenCreate_DoesNotReuseDeletedEmployeeId()
    {
        fixture.Seed(
            SqliteDbFixture.NewEmployee(1),
            SqliteDbFixture.NewEmployee(2),
            SqliteDbFixture.NewEmployee(3));

        using HrDbContext context = fixture.CreateContext();
        EmployeeService service = fixture.CreateEmployeeService(context);

        service.DeleteEmployee(2);
        Employee created = SqliteDbFixture.NewEmployee();
        service.AddEmployee(created);

        Assert.Equal(4, created.Id);
        Assert.Equal(
            new[] { 1, 3, 4 },
            service.GetEmployees().Select(e => e.Id).OrderBy(id => id));
    }

    [Fact]
    public void GetEmployee_ReturnsMatchOrNull()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        EmployeeService service = fixture.CreateEmployeeService(context);

        Employee? employee = service.GetEmployee(1);

        Assert.NotNull(employee);
        Assert.Equal(1, employee!.Id);
        Assert.Null(service.GetEmployee(999));
    }

    [Fact]
    public void UpdateEmployee_ChangesFieldsAndPersistsThem()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using (HrDbContext context = fixture.CreateContext())
        {
            fixture.CreateEmployeeService(context).UpdateEmployee(new Employee
            {
                Id = 1,
                FirstName = "Updated",
                LastName = "Person",
                Position = "Manager",
                Salary = 75000m
            });
        }

        using HrDbContext verification = fixture.CreateContext();
        Employee? employee = verification.Employees.Find(1);
        Assert.NotNull(employee);
        Assert.Equal("Updated", employee!.FirstName);
        Assert.Equal("Person", employee.LastName);
        Assert.Equal("Manager", employee.Position);
        Assert.Equal(75000m, employee.Salary);
    }

    [Fact]
    public void UpdateEmployee_PersistsSalaryWithTwoDecimalPlaces()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using (HrDbContext context = fixture.CreateContext())
        {
            Employee updated = SqliteDbFixture.NewEmployee(1, 12345.67m);
            fixture.CreateEmployeeService(context).UpdateEmployee(updated);
        }

        using HrDbContext verification = fixture.CreateContext();
        Assert.Equal(12345.67m, verification.Employees.Find(1)!.Salary);
    }

    [Fact]
    public void DeleteEmployee_RemovesEmployeeAndPersistsRemoval()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1), SqliteDbFixture.NewEmployee(2));
        using (HrDbContext context = fixture.CreateContext())
        {
            fixture.CreateEmployeeService(context).DeleteEmployee(1);
        }

        using HrDbContext verification = fixture.CreateContext();
        Assert.Null(verification.Employees.Find(1));
        Assert.NotNull(verification.Employees.Find(2));
    }

    [Fact]
    public void UnknownUpdateAndDelete_LeaveStorageUnchanged()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        EmployeeService service = fixture.CreateEmployeeService(context);

        service.UpdateEmployee(SqliteDbFixture.NewEmployee(999));
        service.DeleteEmployee(999);

        Assert.Single(service.GetEmployees());
        Assert.Equal("Test", service.GetEmployee(1)!.FirstName);
    }

    [Fact]
    public void AddEmployee_RejectsSalaryBelowCheckConstraintMinimum()
    {
        using HrDbContext context = fixture.CreateContext();
        EmployeeService service = fixture.CreateEmployeeService(context);

        Assert.Throws<DbUpdateException>(
            () => service.AddEmployee(SqliteDbFixture.NewEmployee(salary: 0m)));
    }

    public void Dispose()
    {
        fixture.Dispose();
    }
}
