using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Newtonsoft.Json;

namespace HRManagement.Data
{
    /// <summary>
    /// Development-only one-time importer that moves the legacy JSON files in Data/legacy
    /// into SQL Server. Remove once every environment has been migrated.
    /// </summary>
    public static class LegacyJsonImporter
    {
        public static void Import(HrDbContext context, IWebHostEnvironment environment, ILogger logger)
        {
            if (context.Employees.Any())
            {
                logger.LogInformation("Employees table is not empty; skipping legacy JSON import.");
                return;
            }

            string legacyDirectory = Path.Combine(environment.ContentRootPath, "Data", "legacy");
            string employeesPath = Path.Combine(legacyDirectory, "employees.json");
            string timeEntriesPath = Path.Combine(legacyDirectory, "timeEntries.json");

            if (!File.Exists(employeesPath))
            {
                logger.LogInformation("No legacy employees.json found at {Path}; skipping import.", employeesPath);
                return;
            }

            List<Employee> employees = ReadEmployees(employeesPath);
            if (employees.Count == 0)
            {
                logger.LogInformation("Legacy employees.json contained no records.");
                return;
            }

            List<TimeEntry> timeEntries = ReadTimeEntries(timeEntriesPath, logger);
            var employeeIds = employees.Select(e => e.Id).ToHashSet();

            foreach (TimeEntry orphan in timeEntries.Where(t => !employeeIds.Contains(t.EmployeeId)).ToList())
            {
                logger.LogWarning(
                    "Dropping legacy time entry for unknown employee {EmployeeId} on {WorkDate}.",
                    orphan.EmployeeId,
                    orphan.WorkDate);
                timeEntries.Remove(orphan);
            }

            DateTime importedUtc = DateTime.UtcNow;
            foreach (Employee employee in employees)
            {
                employee.CreatedUtc = importedUtc;
            }

            foreach (TimeEntry entry in timeEntries)
            {
                entry.Id = 0;
                entry.CreatedUtc = importedUtc;
            }

            bool preserveIds = context.Database.IsSqlServer();

            // EnableRetryOnFailure is configured in Program.cs, so a user-initiated transaction
            // must be executed inside the execution strategy to make the whole import retriable.
            IExecutionStrategy strategy = context.Database.CreateExecutionStrategy();
            strategy.Execute(() =>
            {
                using var transaction = context.Database.BeginTransaction();

                if (preserveIds)
                {
                    context.Database.ExecuteSqlRaw("SET IDENTITY_INSERT dbo.Employees ON");
                }
                else
                {
                    foreach (Employee employee in employees)
                    {
                        employee.Id = 0;
                    }
                }

                context.Employees.AddRange(employees);
                context.SaveChanges();

                if (preserveIds)
                {
                    context.Database.ExecuteSqlRaw("SET IDENTITY_INSERT dbo.Employees OFF");
                    int maxId = employees.Max(e => e.Id);
                    // DBCC CHECKIDENT does not accept parameters; maxId is a database-derived int, not user input.
#pragma warning disable EF1002
                    context.Database.ExecuteSqlRaw(
                        "DBCC CHECKIDENT ('dbo.Employees', RESEED, " + maxId.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")");
#pragma warning restore EF1002
                }

                context.TimeEntries.AddRange(timeEntries);
                context.SaveChanges();
                transaction.Commit();
            });

            logger.LogInformation(
                "Imported {EmployeeCount} employees and {TimeEntryCount} time entries from legacy JSON.",
                employees.Count,
                timeEntries.Count);
        }

        private static List<Employee> ReadEmployees(string path)
        {
            string json = File.ReadAllText(path);
            if (json.TrimStart().StartsWith("["))
            {
                return JsonConvert.DeserializeObject<List<Employee>>(json) ?? new List<Employee>();
            }

            var store = JsonConvert.DeserializeObject<LegacyEmployeeStore>(json);
            return store?.Employees ?? new List<Employee>();
        }

        private static List<TimeEntry> ReadTimeEntries(string path, ILogger logger)
        {
            if (!File.Exists(path))
            {
                logger.LogInformation("No legacy timeEntries.json found at {Path}.", path);
                return new List<TimeEntry>();
            }

            var legacyEntries = JsonConvert.DeserializeObject<List<LegacyTimeEntry>>(File.ReadAllText(path))
                ?? new List<LegacyTimeEntry>();

            return legacyEntries
                .Select(entry => new TimeEntry
                {
                    EmployeeId = entry.EmployeeId,
                    WorkDate = DateOnly.FromDateTime(entry.Date),
                    HoursWorked = entry.HoursWorked
                })
                .ToList();
        }

        private sealed class LegacyEmployeeStore
        {
            public int NextEmployeeId { get; set; } = 1;
            public List<Employee>? Employees { get; set; }
        }

        private sealed class LegacyTimeEntry
        {
            public int EmployeeId { get; set; }
            public DateTime Date { get; set; }
            public decimal HoursWorked { get; set; }
        }
    }
}
