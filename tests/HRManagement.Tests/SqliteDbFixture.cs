using HRManagement.Data;
using HRManagement.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace HRManagement.Tests;

/// <summary>
/// Creates a private SQLite in-memory database per test. SQLite is used instead of the
/// EF in-memory provider so that foreign keys and check constraints are actually enforced.
/// </summary>
public sealed class SqliteDbFixture : IDisposable
{
    private readonly SqliteConnection connection;
    private readonly DbContextOptions<HrDbContext> options;

    public SqliteDbFixture()
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();
        connection.CreateFunction("SYSUTCDATETIME", () => DateTime.UtcNow);

        options = new DbContextOptionsBuilder<HrDbContext>()
            .UseSqlite(connection)
            .Options;

        using HrDbContext context = CreateContext();
        context.Database.EnsureCreated();
    }

    public HrDbContext CreateContext() => new SqliteHrDbContext(options);

    public EmployeeService CreateEmployeeService(HrDbContext context)
    {
        return new EmployeeService(context, NullLogger<EmployeeService>.Instance);
    }

    public TimeTrackingService CreateTimeTrackingService(HrDbContext context)
    {
        return new TimeTrackingService(context, NullLogger<TimeTrackingService>.Instance);
    }

    public void Seed(params Employee[] employees)
    {
        using HrDbContext context = CreateContext();
        context.Employees.AddRange(employees);
        context.SaveChanges();
    }

    public void Seed(IEnumerable<Employee> employees, IEnumerable<TimeEntry> timeEntries)
    {
        using HrDbContext context = CreateContext();
        context.Employees.AddRange(employees);
        context.SaveChanges();
        context.TimeEntries.AddRange(timeEntries);
        context.SaveChanges();
    }

    public static Employee NewEmployee(int id = 0, decimal salary = 50000m)
    {
        return new Employee
        {
            Id = id,
            FirstName = "Test",
            LastName = "Employee",
            Position = "Tester",
            Salary = salary
        };
    }

    public void Dispose()
    {
        connection.Dispose();
    }

    private sealed class SqliteHrDbContext(DbContextOptions<HrDbContext> options) : HrDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<TimeEntry>()
                .Property(entry => entry.HoursWorked)
                .HasConversion<double>();
        }
    }
}
