using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HRManagement.Services;

namespace HRManagement.Pages.Employees
{
    public class DetailsModel : PageModel
    {
        private readonly EmployeeService _employeeService;

        public DetailsModel(EmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        public Employee Employee { get; private set; } = new Employee();

        public IActionResult OnGet(int id)
        {
            var employee = _employeeService.GetEmployee(id);
            if (employee == null)
            {
                return NotFound();
            }
            Employee = employee;
            return Page();
        }
    }
}