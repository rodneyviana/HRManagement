using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;

namespace HRManagement.Pages.Reports
{
    public class TimeTrackingModel : PageModel
    {
        private readonly TimeTrackingService _timeTrackingService;

        public TimeTrackingModel(TimeTrackingService timeTrackingService)
        {
            _timeTrackingService = timeTrackingService;
        }

        public List<TimeEntry>? TimeEntries { get; set; }
        public int? EmployeeId { get; set; }

        public void OnGet(int? employeeId)
        {
            EmployeeId = employeeId;
            if (employeeId.HasValue)
            {
                TimeEntries = _timeTrackingService.GetTimeEntries(employeeId.Value);
            }
        }
    }
}