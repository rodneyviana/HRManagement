using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using HRManagement.Services;

namespace HRManagement.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeController : ControllerBase
    {
        private readonly EmployeeService _employeeService;

        public EmployeeController(EmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        [HttpGet]
        public IActionResult GetEmployees()
        {
            return Ok(_employeeService.GetEmployees());
        }

        [HttpGet("{id}")]
        public IActionResult GetEmployee(int id)
        {
            var employee = _employeeService.GetEmployee(id);
            if (employee == null)
            {
                return NotFound();
            }
            return Ok(employee);
        }

        [HttpPost]
        public IActionResult CreateEmployee(Employee employee)
        {
            try
            {
                _employeeService.AddEmployee(employee);
            }
            catch (DbUpdateException)
            {
                return BadRequest("The employee could not be saved because it violates a database constraint.");
            }

            return CreatedAtAction(nameof(GetEmployee), new { id = employee.Id }, employee);
        }

        [HttpPut("{id}")]
        public IActionResult UpdateEmployee(int id, Employee updatedEmployee)
        {
            var employee = _employeeService.GetEmployee(id);
            if (employee == null)
            {
                return NotFound();
            }

            try
            {
                _employeeService.UpdateEmployee(updatedEmployee);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict("The employee was modified by another user. Reload and try again.");
            }
            catch (DbUpdateException)
            {
                return BadRequest("The employee could not be saved because it violates a database constraint.");
            }

            return NoContent();
        }

        [HttpDelete("{id}")]
        public IActionResult DeleteEmployee(int id)
        {
            var employee = _employeeService.GetEmployee(id);
            if (employee == null)
            {
                return NotFound();
            }

            try
            {
                _employeeService.DeleteEmployee(id);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict("The employee was modified by another user. Reload and try again.");
            }

            return NoContent();
        }
    }
}
