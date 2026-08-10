using System.Linq;
using HRManagement.Data;
using Microsoft.EntityFrameworkCore;

namespace HRManagement.Services
{
    public class EmployeeService
    {
        private readonly HrDbContext context;
        private readonly ILogger<EmployeeService> logger;

        public EmployeeService(HrDbContext context, ILogger<EmployeeService> logger)
        {
            this.context = context;
            this.logger = logger;
        }

        public List<Employee> GetEmployees()
        {
            return context.Employees
                .AsNoTracking()
                .OrderBy(e => e.LastName)
                .ThenBy(e => e.FirstName)
                .ToList();
        }

        public Employee? GetEmployee(int id)
        {
            return context.Employees.FirstOrDefault(e => e.Id == id);
        }

        public void AddEmployee(Employee employee)
        {
            employee.CreatedUtc = DateTime.UtcNow;
            context.Employees.Add(employee);
            context.SaveChanges();
            logger.LogInformation("Added employee {EmployeeId}.", employee.Id);
        }

        public void UpdateEmployee(Employee updatedEmployee)
        {
            var employee = context.Employees.FirstOrDefault(e => e.Id == updatedEmployee.Id);
            if (employee == null)
            {
                return;
            }

            employee.FirstName = updatedEmployee.FirstName;
            employee.LastName = updatedEmployee.LastName;
            employee.Position = updatedEmployee.Position;
            employee.Salary = updatedEmployee.Salary;
            employee.ModifiedUtc = DateTime.UtcNow;
            context.SaveChanges();
            logger.LogInformation("Updated employee {EmployeeId}.", employee.Id);
        }

        public void DeleteEmployee(int id)
        {
            var employee = context.Employees.FirstOrDefault(e => e.Id == id);
            if (employee == null)
            {
                return;
            }

            context.Employees.Remove(employee);
            context.SaveChanges();
            logger.LogInformation("Deleted employee {EmployeeId}.", id);
        }
    }
}
