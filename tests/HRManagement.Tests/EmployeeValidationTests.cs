using System.ComponentModel.DataAnnotations;
using Xunit;

namespace HRManagement.Tests;

public class EmployeeValidationTests
{
    [Fact]
    public void Validate_RejectsMissingRequiredFieldsAndNonPositiveSalary()
    {
        var employee = new Employee();
        var results = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(
            employee,
            new ValidationContext(employee),
            results,
            true);

        Assert.False(isValid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(Employee.FirstName)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(Employee.LastName)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(Employee.Position)));
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(Employee.Salary)));
    }

    [Fact]
    public void Validate_AcceptsCompleteEmployeeInput()
    {
        var employee = new Employee
        {
            FirstName = "Test",
            LastName = "Employee",
            Position = "Tester",
            Salary = 50000m
        };
        var results = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(
            employee,
            new ValidationContext(employee),
            results,
            true);

        Assert.True(isValid);
        Assert.Empty(results);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Validate_RejectsNonPositiveSalary(int salary)
    {
        var employee = new Employee
        {
            FirstName = "Test",
            LastName = "Employee",
            Position = "Tester",
            Salary = salary
        };
        var results = new List<ValidationResult>();

        bool isValid = Validator.TryValidateObject(
            employee,
            new ValidationContext(employee),
            results,
            true);

        Assert.False(isValid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(Employee.Salary)));
    }
}
