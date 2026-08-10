using System.Linq;
using HRManagement.Data;
using Microsoft.EntityFrameworkCore;

public class TimeTrackingService
{
    private readonly HrDbContext context;
    private readonly ILogger<TimeTrackingService> logger;

    public TimeTrackingService(HrDbContext context, ILogger<TimeTrackingService> logger)
    {
        this.context = context;
        this.logger = logger;
    }

    public void AddTimeEntry(TimeEntry entry)
    {
        entry.CreatedUtc = DateTime.UtcNow;
        context.TimeEntries.Add(entry);
        context.SaveChanges();
        logger.LogInformation("Added time entry {TimeEntryId} for employee {EmployeeId}.", entry.Id, entry.EmployeeId);
    }

    public List<TimeEntry> GetTimeEntries(int employeeId)
    {
        return context.TimeEntries
            .AsNoTracking()
            .Where(entry => entry.EmployeeId == employeeId)
            .OrderBy(entry => entry.WorkDate)
            .ToList();
    }
}
