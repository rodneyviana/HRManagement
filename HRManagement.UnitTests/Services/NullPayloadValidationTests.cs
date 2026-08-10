using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using HRManagement.Services;

namespace HRManagement.UnitTests
{
    /// <summary>
    /// Covers the validation added when the JSON payload deserializes to null,
    /// which previously left the backing collections null and threw on first use.
    /// </summary>
    [TestClass]
    public class NullPayloadValidationTests
    {
        private static void RunInTempDataDirectory(string fileName, string fileContent, Action action)
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                string dataDir = Path.Combine(tempDir, "Data");
                Directory.CreateDirectory(dataDir);
                File.WriteAllText(Path.Combine(dataDir, fileName), fileContent);

                Directory.SetCurrentDirectory(tempDir);
                action();
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void EmployeeService_NullJsonPayload_LoadsEmptyList()
        {
            RunInTempDataDirectory("employees.json", "null", () =>
            {
                var service = new EmployeeService();

                var employees = service.GetEmployees();

                Assert.IsNotNull(employees, "A null payload must degrade to an empty list.");
                Assert.IsEmpty(employees);
            });
        }

        [TestMethod]
        public void EmployeeService_NullJsonPayload_AddEmployeeDoesNotThrow()
        {
            RunInTempDataDirectory("employees.json", "null", () =>
            {
                var service = new EmployeeService();

                service.AddEmployee(new Employee { FirstName = "Ada", LastName = "Lovelace", Position = "Engineer", Salary = 100000m });

                Assert.HasCount(1, service.GetEmployees());
                Assert.AreEqual(1, service.GetEmployees().Single().Id);
            });
        }

        [TestMethod]
        public void EmployeeService_WhitespaceJsonPayload_LoadsEmptyList()
        {
            RunInTempDataDirectory("employees.json", "   ", () =>
            {
                var service = new EmployeeService();

                Assert.IsEmpty(service.GetEmployees());
            });
        }

        [TestMethod]
        public void EmployeeService_GetEmployee_UnknownId_ReturnsNull()
        {
            RunInTempDataDirectory("employees.json", "null", () =>
            {
                var service = new EmployeeService();

                Employee? employee = service.GetEmployee(42);

                Assert.IsNull(employee, "GetEmployee is declared nullable and must return null for a missing id.");
            });
        }

        [TestMethod]
        public void TimeTrackingService_NullJsonPayload_ReturnsNoEntries()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();

                var entries = service.GetTimeEntries(1);

                Assert.IsNotNull(entries);
                Assert.IsEmpty(entries.ToList());
            });
        }

        [TestMethod]
        public void TimeTrackingService_NullJsonPayload_AddTimeEntryDoesNotThrow()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();

                service.AddTimeEntry(new TimeEntry { EmployeeId = 7, Date = new DateTime(2024, 1, 15), HoursWorked = 8 });

                Assert.HasCount(1, service.GetTimeEntries(7).ToList());
            });
        }

        [TestMethod]
        public void TimeTrackingService_NullJsonPayload_DeleteEntriesDoesNotThrow()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();

                service.DeleteTimeEntriesForEmployee(7);

                Assert.IsEmpty(service.GetTimeEntries(7).ToList());
            });
        }
    }
}
