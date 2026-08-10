using HRManagement.Data;
using HRManagement.Pages.Employees;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Xunit;

namespace HRManagement.Tests;

public class DeleteModelTests : IDisposable
{
    private readonly SqliteDbFixture fixture = new();

    [Fact]
    public void GetThenPost_DeletesEmployeeUsingBoundId()
    {
        fixture.Seed(SqliteDbFixture.NewEmployee(1));
        using HrDbContext context = fixture.CreateContext();
        var pageModel = new DeleteModel(fixture.CreateEmployeeService(context));

        Assert.IsType<PageResult>(pageModel.OnGet(1));
        Assert.Equal(1, pageModel.Id);

        IActionResult result = pageModel.OnPost();

        var redirect = Assert.IsType<RedirectToPageResult>(result);
        Assert.Equal("Index", redirect.PageName);

        using HrDbContext verification = fixture.CreateContext();
        Assert.Null(verification.Employees.Find(1));
    }

    public void Dispose() => fixture.Dispose();
}
