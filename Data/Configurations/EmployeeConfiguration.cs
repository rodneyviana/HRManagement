using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HRManagement.Data
{
    public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
    {
        public void Configure(EntityTypeBuilder<Employee> builder)
        {
            builder.ToTable("Employees", table =>
            {
                table.HasCheckConstraint("CK_Employees_Salary", "[Salary] >= 0.01");
            });

            builder.HasKey(e => e.Id);
            builder.Property(e => e.Id).ValueGeneratedOnAdd();

            builder.Property(e => e.FirstName).IsRequired().HasMaxLength(100);
            builder.Property(e => e.LastName).IsRequired().HasMaxLength(100);
            builder.Property(e => e.Position).IsRequired().HasMaxLength(100);

            builder.Property(e => e.Salary).HasPrecision(18, 2);

            builder.Property(e => e.CreatedUtc)
                .HasColumnType("datetime2(3)")
                .HasDefaultValueSql("SYSUTCDATETIME()");
            builder.Property(e => e.ModifiedUtc).HasColumnType("datetime2(3)");

            builder.Property(e => e.RowVersion).IsRowVersion();

            builder.HasIndex(e => new { e.LastName, e.FirstName })
                .HasDatabaseName("IX_Employees_LastName_FirstName");
        }
    }
}
