using Microsoft.EntityFrameworkCore;

namespace HRManagement.Data
{
    /// <summary>
    /// Entity Framework Core context for the HR Management SQL Server database.
    /// </summary>
    public class HrDbContext : DbContext
    {
        public HrDbContext(DbContextOptions<HrDbContext> options) : base(options)
        {
        }

        public DbSet<Employee> Employees => Set<Employee>();

        public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfiguration(new EmployeeConfiguration());
            modelBuilder.ApplyConfiguration(new TimeEntryConfiguration());
        }
    }
}
