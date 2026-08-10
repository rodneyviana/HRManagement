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
    public class DeletePageTests
    {
        private static string DataFilePath => Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json");

        private static void EnsureDataFileDeleted()
        {
            try
            {
                if (File.Exists(DataFilePath))
                {
                    File.Delete(DataFilePath);
                }

                var dataDir = Path.GetDirectoryName(DataFilePath);
                if (Directory.Exists(dataDir) && Directory.GetFiles(dataDir).Length == 0)
                {
                    Directory.Delete(dataDir);
                }
            }
            catch
            {
                // best-effort cleanup for test isolation; swallow exceptions to not mask test failures
            }
        }

        [TestMethod]
        public void Constructor_WithValidService_CreatesInstance()
        {
            // Arrange
            EnsureDataFileDeleted();
            var employeeService = new EmployeeService();

            // Act
            var model = new DeleteModel(employeeService);

            // Assert
            Assert.IsNotNull(model);
        }

        [TestMethod]
        public void OnGet_EmployeeExists_ReturnsPageAndSetsEmployee()
        {
            // Arrange
            EnsureDataFileDeleted();
            var employeeService = new EmployeeService();
            var toAdd = new Employee { FirstName = "Alice", LastName = "Smith", Position = "Dev", Salary = 50000 };
            employeeService.AddEmployee(toAdd); // will create employee with Id = 1

            var model = new DeleteModel(employeeService);

            try
            {
                // Act
                var result = model.OnGet(1);

                // Assert
                Assert.IsInstanceOfType(result, typeof(PageResult));
                Assert.IsNotNull(model.Employee);
                Assert.AreEqual(1, model.Employee.Id);
                Assert.AreEqual("Alice", model.Employee.FirstName);
            }
            finally
            {
                EnsureDataFileDeleted();
            }
        }

        [TestMethod]
        public void OnGet_EmployeeDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            EnsureDataFileDeleted();
            var employeeService = new EmployeeService();
            var model = new DeleteModel(employeeService);

            // Act
            var result = model.OnGet(999);

            // Assert
            Assert.IsInstanceOfType(result, typeof(NotFoundResult));
            Assert.AreEqual(0, model.Employee.Id, "Employee must be left unpopulated when the id is not found.");
        }

        [TestMethod]
        public void OnPost_ExistingEmployee_DeletesAndRedirects()
        {
            // Arrange
            EnsureDataFileDeleted();
            var employeeService = new EmployeeService();
            var toAdd = new Employee { FirstName = "Bob", LastName = "Jones", Position = "QA", Salary = 40000 };
            employeeService.AddEmployee(toAdd); // Id = 1

            var model = new DeleteModel(employeeService)
            {
                Employee = new Employee { Id = 1 }
            };

            try
            {
                // Pre-assert employee exists
                Assert.IsNotNull(employeeService.GetEmployee(1));

                // Act
                var result = model.OnPost();

                // Assert
                Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));
                var redirect = (RedirectToPageResult)result;
                Assert.AreEqual("Index", redirect.PageName);

                // Employee should have been removed
                Assert.IsNull(employeeService.GetEmployee(1));
            }
            finally
            {
                EnsureDataFileDeleted();
            }
        }

        [TestMethod]
        public void OnPost_NonExistingEmployee_RedirectsWithoutThrowing()
        {
            // Arrange
            EnsureDataFileDeleted();
            var employeeService = new EmployeeService();
            var model = new DeleteModel(employeeService)
            {
                Employee = new Employee { Id = 12345 }
            };

            // Act
            var result = model.OnPost();

            // Assert
            Assert.IsInstanceOfType(result, typeof(RedirectToPageResult));
            var redirect = (RedirectToPageResult)result;
            Assert.AreEqual("Index", redirect.PageName);
        }
    }
}
