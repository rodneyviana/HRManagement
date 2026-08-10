using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HRManagement.Services;

namespace HRManagement.Pages.Employees
{
    public class DeleteModel : PageModel
    {
        private readonly EmployeeService _employeeService;

        public DeleteModel(EmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        public Employee Employee { get; private set; } = new Employee();

        [BindProperty]
        public int Id { get; set; }

        public IActionResult OnGet(int id)
        {
            var employee = _employeeService.GetEmployee(id);
            if (employee == null)
            {
                return NotFound();
            }
            Employee = employee;
            Id = employee.Id;
            return Page();
        }

        public IActionResult OnPost()
        {
            _employeeService.DeleteEmployee(Id);
            return RedirectToPage("Index");
        }
    }
}