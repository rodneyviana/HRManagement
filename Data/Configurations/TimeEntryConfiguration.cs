using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRManagement.Data
{
    public class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
    {
        public void Configure(EntityTypeBuilder<TimeEntry> builder)
        {
            builder.ToTable("TimeEntries", table =>
            {
                table.HasCheckConstraint("CK_TimeEntries_Hours", "[HoursWorked] > 0 AND [HoursWorked] <= 24");
            });

            builder.HasKey(t => t.Id);
            builder.Property(t => t.Id).ValueGeneratedOnAdd();

            builder.Property(t => t.WorkDate).HasColumnType("date");
            builder.Property(t => t.HoursWorked).HasPrecision(5, 2);

            builder.Property(t => t.CreatedUtc)
                .HasColumnType("datetime2(3)")
                .HasDefaultValueSql("SYSUTCDATETIME()");

            builder.Property(t => t.RowVersion).IsRowVersion();

            builder.HasOne(t => t.Employee)
                .WithMany(e => e.TimeEntries)
                .HasForeignKey(t => t.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TimeEntries_Employees");

            builder.HasIndex(t => new { t.EmployeeId, t.WorkDate })
                .HasDatabaseName("IX_TimeEntries_EmployeeId_WorkDate");
        }
    }
}
