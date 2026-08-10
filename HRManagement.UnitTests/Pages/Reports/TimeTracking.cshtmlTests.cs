using Microsoft.VisualStudio.TestTools.UnitTesting;
using HRManagement.Pages.Reports;
using HRManagement.Services;
using System;
using System.Linq;

namespace HRManagement.UnitTests
{
    [TestClass]
    public class TimeTrackingCshtmlTests
    {
        [TestMethod]
        public void Constructor_WithValidServices_DoesNotThrow()
        {
            // Arrange
            var timeTrackingService = new TimeTrackingService();
            var employeeService = new EmployeeService();

            // Act
            var model = new TimeTrackingModel(timeTrackingService, employeeService);

            // Assert
            Assert.IsNotNull(model);
        }

        [TestMethod]
        public void OnGet_NullEmployeeId_DoesNotSetTimeEntries()
        {
            // Arrange
            var timeTrackingService = new TimeTrackingService();
            var employeeService = new EmployeeService();
            var model = new TimeTrackingModel(timeTrackingService, employeeService);

            // Act
            model.OnGet(null);

            // Assert
            Assert.IsNull(model.EmployeeId);
            Assert.IsNull(model.TimeEntries);
        }

        [TestMethod]
        public void OnGet_WithNoMatchingEntries_SetsEmptyTimeEntriesList()
        {
            // Arrange
            var timeTrackingService = new TimeTrackingService();
            var employeeService = new EmployeeService();
            var model = new TimeTrackingModel(timeTrackingService, employeeService);

            // Use an id that is unlikely to exist
            int employeeId = int.MaxValue;

            // Act
            model.OnGet(employeeId);

            // Assert
            Assert.AreEqual(employeeId, model.EmployeeId);
            Assert.IsNotNull(model.TimeEntries);
            Assert.IsEmpty(model.TimeEntries);
        }

        [TestMethod]
        public void OnGet_WithMatchingEntries_PopulatesTimeEntries()
        {
            // Arrange
            var timeTrackingService = new TimeTrackingService();
            var employeeService = new EmployeeService();
            var model = new TimeTrackingModel(timeTrackingService, employeeService);

            int employeeId = 12345;

            var entry = new TimeEntry { EmployeeId = employeeId, Date = DateTime.UtcNow.Date, HoursWorked = 8 };
            // Add an entry for the employee
            timeTrackingService.AddTimeEntry(entry);

            // Act
            model.OnGet(employeeId);

            // Assert
            Assert.AreEqual(employeeId, model.EmployeeId);
            Assert.IsNotNull(model.TimeEntries);
            Assert.IsTrue(model.TimeEntries.Any(e => e.EmployeeId == employeeId && e.HoursWorked == 8));
        }
    }
}
