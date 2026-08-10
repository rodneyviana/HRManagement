using System;
using System.IO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using HRManagement.Pages.Employees;
using HRManagement.Services;

namespace HRManagement.UnitTests
{
    [TestClass]
    public class Edit_cshtmlTests
    {
        private string CreateAndEnterTempDirectory()
        {
            string original = Directory.GetCurrentDirectory();
            string temp = Path.Combine(Path.GetTempPath(), "HRTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(temp);
            Directory.CreateDirectory(Path.Combine(temp, "Data"));
            Directory.SetCurrentDirectory(temp);
            return original;
        }

        private void RestoreAndCleanupDirectory(string original)
        {
            try
            {
                string current = Directory.GetCurrentDirectory();
                Directory.SetCurrentDirectory(original);
                if (Directory.Exists(current))
                {
                    Directory.Delete(current, true);
                }
            }
            catch
            {
                // best-effort cleanup
            }
        }

        [TestMethod]
        public void EditModel_Constructor_WithEmployeeService_InstanceCreatedAndEmployeeInitialized()
        {
            // Arrange
            string original = CreateAndEnterTempDirectory();
            try
            {
                var service = new EmployeeService();

                // Act
                var model = new EditModel(service);

                // Assert
                Assert.IsNotNull(model);
                Assert.IsNotNull(model.Employee);
                Assert.AreEqual(0, model.Employee.Id);
            }
            finally
            {
                RestoreAndCleanupDirectory(original);
            }
        }

        [TestMethod]
        public void OnGet_WhenEmployeeExists_ReturnsPageAndSetsEmployee()
        {
            // Arrange
            string original = CreateAndEnterTempDirectory();
            try
            {
                var service = new EmployeeService();
                var toAdd = new Employee { FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 100m };
                service.AddEmployee(toAdd); // will get Id = 1

                var model = new EditModel(service);

                // Act
                var result = model.OnGet(1);

                // Assert
                Assert.IsInstanceOfType(result, typeof(PageResult));
                Assert.IsNotNull(model.Employee);
                Assert.AreEqual(1, model.Employee.Id);
                Assert.AreEqual("John", model.Employee.FirstName);
            }
            finally
            {
                RestoreAndCleanupDirectory(original);
            }
        }

        [TestMethod]
        public void OnGet_WhenEmployeeDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            string original = CreateAndEnterTempDirectory();
            try
            {
                var service = new EmployeeService();
                var model = new EditModel(service);

                // Act
                var result = model.OnGet(999);

                // Assert
                Assert.IsInstanceOfType(result, typeof(NotFoundResult));
                Assert.AreEqual(0, model.Employee.Id, "Employee must be left unpopulated when the id is not found.");
            }
            finally
            {
                RestoreAndCleanupDirectory(original);
            }
        }

        [TestMethod]
        public void OnPost_WhenModelStateInvalid_ReturnsPageAndDoesNotUpdateEmployee()
        {
            // Arrange
            string original = CreateAndEnterTempDirectory();
            try
            {
                var service = new EmployeeService();
                var toAdd = new Employee { FirstName = "A", LastName = "B", Position = "X", Salary = 10m };
                service.AddEmployee(toAdd); // Id = 1

                var model = new EditModel(service);
                // simulate binding
                model.Employee = new Employee { Id = 1, FirstName = "Changed", LastName = "B", Position = "X", Salary = 20m };
                model.ModelState.AddModelError("FirstName", "Required");

                // Act
                var result = model.OnPost();

                // Assert
                Assert.IsInstanceOfType(result, typeof(PageResult));
                // verify service employee was not updated
                var stored = service.GetEmployee(1);
                Assert.AreEqual("A", stored.FirstName);
                Assert.AreEqual(10m, stored.Salary);
            }
            finally
            {
                RestoreAndCleanupDirectory(original);
            }
        }

        [TestMethod]
        public void OnPost_WhenModelStateValid_UpdatesEmployeeAndRedirectsToIndex()
        {
            // Arrange
            string original = CreateAndEnterTempDirectory();
            try
            {
                var service = new EmployeeService();
                var toAdd = new Employee { FirstName = "Old", LastName = "Name", Position = "X", Salary = 50m };
                service.AddEmployee(toAdd); // Id = 1

                var model = new EditModel(service);
                model.Employee = new Employee { Id = 1, FirstName = "New", LastName = "Name", Position = "X", Salary = 75m };

                // Act
                var result = model.OnPost();

                // Assert
                Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));
                var redirect = (RedirectToPageResult)result;
                Assert.AreEqual("Index", redirect.PageName);

                var stored = service.GetEmployee(1);
                Assert.IsNotNull(stored);
                Assert.AreEqual("New", stored.FirstName);
                Assert.AreEqual(75m, stored.Salary);
            }
            finally
            {
                RestoreAndCleanupDirectory(original);
            }
        }
    }
}
