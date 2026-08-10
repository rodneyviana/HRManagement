using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HRManagement.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;

namespace HRManagement.UnitTests
{
    /// <summary>
    /// Regression coverage for employee ID generation.
    ///
    /// AddEmployee previously assigned <c>employees.Count + 1</c>, which assumes
    /// Count == max(Id). DeleteEmployee removes an item without renumbering, so
    /// that assumption breaks and the next insert can duplicate an existing ID.
    /// </summary>
    [TestClass]
    public class EmployeeIdGenerationTests
    {
        private string _originalDir = null!;
        private string _tempDir = null!;

        [TestInitialize]
        public void TestInitialize()
        {
            _originalDir = Directory.GetCurrentDirectory();
            _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(Path.Combine(_tempDir, "Data"));
            Directory.SetCurrentDirectory(_tempDir);
        }

        [TestCleanup]
        public void TestCleanup()
        {
            Directory.SetCurrentDirectory(_originalDir);
            try
            {
                Directory.Delete(_tempDir, true);
            }
            catch
            {
                // Best effort cleanup; a leftover temp folder must not fail the test.
            }
        }

        private static void SeedEmployees(int count)
        {
            var seeded = new List<object>();
            for (int i = 1; i <= count; i++)
            {
                seeded.Add(new { Id = i, FirstName = "First" + i, LastName = "Last" + i, Position = "Dev", Salary = 50000.0 });
            }

            File.WriteAllText(
                Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json"),
                JsonConvert.SerializeObject(seeded));
        }

        private static void SeedTimeEntries(params int[] employeeIds)
        {
            var seeded = employeeIds
                .Select(id => new { EmployeeId = id, Date = "2024-01-01T00:00:00", HoursWorked = 8 })
                .ToList();

            File.WriteAllText(
                Path.Combine(Directory.GetCurrentDirectory(), "Data", "timeEntries.json"),
                JsonConvert.SerializeObject(seeded));
        }

        [TestMethod]
        public void AddEmployee_AfterDeletingMiddleEmployee_DoesNotProduceDuplicateId()
        {
            SeedEmployees(3);
            var service = new EmployeeService();

            service.DeleteEmployee(2);
            service.AddEmployee(new Employee { FirstName = "New", LastName = "Hire", Position = "Dev", Salary = 1000m });

            var ids = service.GetEmployees().Select(e => e.Id).ToList();

            CollectionAssert.AllItemsAreUnique(
                ids,
                "Deleting a middle employee and then adding one produced a duplicate ID. "
                    + "AddEmployee must not derive the ID from employees.Count.");
            Assert.AreEqual(4, ids.Max(), "The new employee should have received max(Id) + 1.");
        }

        [TestMethod]
        public void AddEmployee_AfterDeletingHighestEmployee_DoesNotProduceDuplicateId()
        {
            SeedEmployees(3);
            var service = new EmployeeService();

            service.DeleteEmployee(3);
            service.AddEmployee(new Employee { FirstName = "New", LastName = "Hire", Position = "Dev", Salary = 1000m });

            var ids = service.GetEmployees().Select(e => e.Id).ToList();

            CollectionAssert.AllItemsAreUnique(ids);

            // Known gap (Option A): ID 3 is recycled here because the fix derives from
            // max(Id) of the surviving records. Uniqueness holds, but the retired ID
            // is reissued. Eliminating reuse requires a persisted monotonic counter.
            Assert.AreEqual(1, ids.Count(id => id == 3), "Exactly one record should hold ID 3.");
        }

        [TestMethod]
        public void AddEmployee_OnEmptyList_AssignsIdOne()
        {
            SeedEmployees(0);
            var service = new EmployeeService();

            service.AddEmployee(new Employee { FirstName = "First", LastName = "Hire", Position = "Dev", Salary = 1000m });

            Assert.AreEqual(1, service.GetEmployees().Single().Id);
        }

        [TestMethod]
        public void AddEmployee_PersistsUniqueIdsToFile()
        {
            SeedEmployees(3);
            var service = new EmployeeService();

            service.DeleteEmployee(2);
            service.AddEmployee(new Employee { FirstName = "New", LastName = "Hire", Position = "Dev", Salary = 1000m });

            var persisted = JsonConvert.DeserializeObject<List<Employee>>(
                File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json")))!;

            CollectionAssert.AllItemsAreUnique(
                persisted.Select(e => e.Id).ToList(),
                "Duplicate IDs were written to employees.json, so the corruption survives a restart.");
        }

        [TestMethod]
        public void DeleteEmployee_CascadesToTimeEntries()
        {
            SeedEmployees(3);
            SeedTimeEntries(1, 3, 3);

            var timeTrackingService = new TimeTrackingService();
            var service = new EmployeeService(timeTrackingService);

            service.DeleteEmployee(3);

            Assert.AreEqual(
                0,
                timeTrackingService.GetTimeEntries(3).Count(),
                "Time entries for the deleted employee remain, so a recycled ID would inherit them.");
            Assert.AreEqual(1, timeTrackingService.GetTimeEntries(1).Count(), "Other employees' entries must be untouched.");
        }

        [TestMethod]
        public void DeleteEmployee_WithoutTimeTrackingService_DoesNotThrow()
        {
            SeedEmployees(2);
            var service = new EmployeeService();

            service.DeleteEmployee(1);

            Assert.AreEqual(1, service.GetEmployees().Count);
        }
    }
}
