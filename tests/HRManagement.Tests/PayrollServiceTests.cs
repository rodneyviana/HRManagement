using System.Globalization;
using Xunit;

namespace HRManagement.Tests;

public class PayrollServiceTests
{
    [Theory]
    [InlineData("1000", "100", "200", "900")]
    [InlineData("1234.56", "123.456", "246.912", "1111.104")]
    [InlineData("0.01", "0.001", "0.002", "0.009")]
    public void CalculatePayroll_AppliesExpectedFormula(
        string salaryText,
        string bonusText,
        string taxText,
        string netSalaryText)
    {
        decimal salary = decimal.Parse(salaryText, CultureInfo.InvariantCulture);
        var employee = new Employee { Id = 42, Salary = salary };
        var service = new PayrollService();

        Payroll payroll = service.CalculatePayroll(employee);

        Assert.Equal(42, payroll.EmployeeId);
        Assert.Equal(salary, payroll.BaseSalary);
        Assert.Equal(decimal.Parse(bonusText, CultureInfo.InvariantCulture), payroll.Bonus);
        Assert.Equal(decimal.Parse(taxText, CultureInfo.InvariantCulture), payroll.Tax);
        Assert.Equal(decimal.Parse(netSalaryText, CultureInfo.InvariantCulture), payroll.NetSalary);
    }
}
