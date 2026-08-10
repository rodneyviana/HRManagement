using Microsoft.EntityFrameworkCore;

namespace HRManagement.Data
{
    /// <summary>
    /// Optionally applies pending migrations and, in Development only, imports the legacy JSON
    /// data so a fresh clone has something to display.
    /// </summary>
    public static class DatabaseInitializer
    {
        /// <param name="runMigrations">
        /// When false the schema is assumed to be managed out-of-band, which allows the runtime
        /// identity to be granted read/write permissions only.
        /// </param>
        public static void Initialize(IServiceProvider services, IWebHostEnvironment environment, bool runMigrations = true)
        {
            using IServiceScope scope = services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<HrDbContext>();
            var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
            ILogger logger = loggerFactory.CreateLogger(typeof(DatabaseInitializer).FullName!);

            if (runMigrations)
            {
                context.Database.Migrate();
            }
            else
            {
                logger.LogInformation("Skipping startup migrations; the database schema is managed outside the application.");
            }

            if (environment.IsDevelopment())
            {
                LegacyJsonImporter.Import(context, environment, logger);
            }
        }
    }
}
