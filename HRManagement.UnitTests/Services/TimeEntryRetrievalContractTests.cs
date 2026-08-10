using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Linq;
using HRManagement.Services;

namespace HRManagement.UnitTests
{
    /// <summary>
    /// Pins the observable contract of <see cref="TimeTrackingService.GetTimeEntries(int)"/>:
    /// an eagerly materialized, source-ordered, exact-match snapshot that shares element
    /// references with the service. These guard the simplification of the method body
    /// against a future regression to deferred LINQ or an added sort.
    /// </summary>
    [TestClass]
    public class TimeEntryRetrievalContractTests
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
        public void GetTimeEntries_ResultIsSnapshot_UnaffectedByLaterAdd()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 1, 1), HoursWorked = 8 });

                var snapshot = service.GetTimeEntries(1);
                Assert.HasCount(1, snapshot.ToList());

                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 1, 2), HoursWorked = 4 });

                Assert.HasCount(1, snapshot.ToList(), "The returned sequence must be eagerly materialized, so a later AddTimeEntry cannot alter it.");
                Assert.HasCount(2, service.GetTimeEntries(1).ToList(), "A fresh call must observe the newly added entry.");
            });
        }

        [TestMethod]
        public void GetTimeEntries_PreservesInsertionOrder_AndDoesNotSortByDate()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 3, 10), HoursWorked = 3 });
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 1, 5), HoursWorked = 1 });
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 2, 20), HoursWorked = 2 });

                var entries = service.GetTimeEntries(1).ToList();

                Assert.HasCount(3, entries);
                CollectionAssert.AreEqual(
                    new[] { new DateTime(2024, 3, 10), new DateTime(2024, 1, 5), new DateTime(2024, 2, 20) },
                    entries.Select(e => e.Date).ToArray(),
                    "Entries must be returned in source order; no date sorting is applied.");
            });
        }

        [TestMethod]
        public void GetTimeEntries_FiltersOnExactEmployeeId_ExcludingOtherEmployees()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 1, 1), HoursWorked = 8 });
                service.AddTimeEntry(new TimeEntry { EmployeeId = 2, Date = new DateTime(2024, 1, 2), HoursWorked = 6 });
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2024, 1, 3), HoursWorked = 7 });

                var entries = service.GetTimeEntries(1).ToList();

                Assert.HasCount(2, entries);
                Assert.IsTrue(entries.All(e => e.EmployeeId == 1), "Only exact EmployeeId matches may be returned.");
                Assert.IsEmpty(service.GetTimeEntries(3).ToList(), "An employee with no entries must yield an empty sequence.");
            });
        }

        [TestMethod]
        public void GetTimeEntries_ReturnsSharedElementReferences_NotClones()
        {
            RunInTempDataDirectory("timeEntries.json", "null", () =>
            {
                var service = new TimeTrackingService();
                var added = new TimeEntry { EmployeeId = 9, Date = new DateTime(2024, 5, 1), HoursWorked = 5 };
                service.AddTimeEntry(added);

                var returned = service.GetTimeEntries(9).ToList().Single();

                Assert.IsTrue(ReferenceEquals(added, returned), "The copy must stay shallow; elements are shared references, not clones.");
            });
        }
    }
}
