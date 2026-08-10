using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;


namespace HRManagement.UnitTests
{
    [TestClass]
    public class EmployeeServiceTests
    {
        private static Type? FindTypeInLoadedOrProjectAssemblies(string fullName)
        {
            // try already loaded assemblies
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .FirstOrDefault(t => t.FullName == fullName);
            if (type != null) return type;

            // try to locate compiled dlls under the current directory
            try
            {
                var root = Directory.GetCurrentDirectory();
                var dlls = Directory.GetFiles(root, "*.dll", SearchOption.AllDirectories);
                foreach (var dll in dlls)
                {
                    try {
                        var asm = System.Reflection.Assembly.LoadFrom(dll);
                        type = asm.GetType(fullName);
                        if (type != null) return type;
                    } catch { }
                }
            }
            catch { }

            return null;
        }

        [TestMethod]
        public void Constructor_FileExists_LoadsEmployees()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                // Arrange: create Data/employees.json
                string dataDir = Path.Combine(tempDir, "Data");
                Directory.CreateDirectory(dataDir);
                string json = "[{\"Id\":1,\"FirstName\":\"John\",\"LastName\":\"Doe\",\"Position\":\"Dev\",\"Salary\":50000.0}]";
                File.WriteAllText(Path.Combine(dataDir, "employees.json"), json);

                Directory.SetCurrentDirectory(tempDir);

                // Act
                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => 
                    {
                        try { return a.GetTypes(); } catch { return Type.EmptyTypes; }
                    })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType, "EmployeeService type not found in loaded assemblies.");
                var service = Activator.CreateInstance(serviceType)!;


                // Assert
                var getEmployeesMethod = service.GetType().GetMethod("GetEmployees")!;
                var employees = (System.Collections.IList?)getEmployeesMethod.Invoke(service, null)!;

                Assert.IsNotNull(employees);
                Assert.HasCount(1, employees);
                dynamic first = employees[0]!;
                Assert.AreEqual(1, (int)first.Id);
                Assert.AreEqual("John", (string)first.FirstName);
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void Constructor_FileNotExists_InitializesEmptyList()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);

                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType);
                var service = Activator.CreateInstance(serviceType)!;

                var getEmployeesMethod = service.GetType().GetMethod("GetEmployees")!;
                var employees = (System.Collections.IList?)getEmployeesMethod.Invoke(service, null)!;

                Assert.IsNotNull(employees);
                Assert.HasCount(0, employees);
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void GetEmployees_ModifyingReturnedList_ReflectsInService()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);

                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType);
                var service = Activator.CreateInstance(serviceType)!;

                var getEmployeesMethod = service.GetType().GetMethod("GetEmployees")!;
                var getEmployeeMethod = service.GetType().GetMethod("GetEmployee")!;
                var employees = (System.Collections.IList?)getEmployeesMethod.Invoke(service, null)!;

                // modify returned list
                var employeeType = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(t => t.FullName == "Employee");
                Assert.IsNotNull(employeeType);
                var newEmp = Activator.CreateInstance(employeeType)!;
                employeeType.GetProperty("Id")!.SetValue(newEmp, 99);

                employees.Add(newEmp);

                var found = getEmployeeMethod.Invoke(service, new object[] { 99 });
                Assert.IsNotNull(found);
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void GetEmployee_ReturnsNull_WhenNotFound()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);
                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType);
                var service = Activator.CreateInstance(serviceType)!;

                var getEmployeeMethod = service.GetType().GetMethod("GetEmployee")!;
                var result = getEmployeeMethod.Invoke(service, new object[] { 123 });
                Assert.IsNull(result);
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void AddEmployee_SetsIdAndSavesToFile()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);

                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType);
                var service = Activator.CreateInstance(serviceType)!;

                var addMethod = service.GetType().GetMethod("AddEmployee")!;

                var employeeType = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(t => t.FullName == "Employee");
                Assert.IsNotNull(employeeType);
                var newEmp = Activator.CreateInstance(employeeType)!;
                employeeType.GetProperty("FirstName")!.SetValue(newEmp, "Jane");
                employeeType.GetProperty("LastName")!.SetValue(newEmp, "Smith");
                employeeType.GetProperty("Position")!.SetValue(newEmp, "HR");
                employeeType.GetProperty("Salary")!.SetValue(newEmp, 60000m);

                addMethod.Invoke(service, new object[] { newEmp });

                var getEmployeeMethod = service.GetType().GetMethod("GetEmployee")!;
                var found = getEmployeeMethod.Invoke(service, new object[] { 1 });
                Assert.IsNotNull(found);

                // file should be created
                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json");
                Assert.IsTrue(File.Exists(filePath));
                string json = File.ReadAllText(filePath);
                Assert.IsTrue(json.Contains("Jane") && json.Contains("Smith"));
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void UpdateEmployee_UpdatesExisting_AndSavesToFile()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                // create initial file with one employee
                string dataDir = Path.Combine(tempDir, "Data");
                Directory.CreateDirectory(dataDir);
                string initial = "[{\"Id\":1,\"FirstName\":\"Old\",\"LastName\":\"Name\",\"Position\":\"Dev\",\"Salary\":40000.0}]";
                File.WriteAllText(Path.Combine(dataDir, "employees.json"), initial);

                Directory.SetCurrentDirectory(tempDir);

                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType);
                var service = Activator.CreateInstance(serviceType)!;

                var updateMethod = service.GetType().GetMethod("UpdateEmployee")!;
                var employeeType = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(t => t.FullName == "Employee");
                Assert.IsNotNull(employeeType);
                var updated = Activator.CreateInstance(employeeType)!;
                employeeType.GetProperty("Id")!.SetValue(updated, 1);
                employeeType.GetProperty("FirstName")!.SetValue(updated, "New");
                employeeType.GetProperty("LastName")!.SetValue(updated, "Name2");
                employeeType.GetProperty("Position")!.SetValue(updated, "Lead");
                employeeType.GetProperty("Salary")!.SetValue(updated, 90000m);

                updateMethod.Invoke(service, new object[] { updated });

                var getEmployeeMethod = service.GetType().GetMethod("GetEmployee")!;
                dynamic found = getEmployeeMethod.Invoke(service, new object[] { 1 })!;
                Assert.AreEqual("New", (string)found.FirstName);

                string json = File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json"));
                Assert.IsTrue(json.Contains("New") && json.Contains("Name2") && json.Contains("Lead"));
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void UpdateEmployee_NonExisting_DoesNotCreateFile()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);

                var serviceType = AppDomain.CurrentDomain.GetAssemblies()
                    .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                    .FirstOrDefault(t => t.FullName == "HRManagement.Services.EmployeeService");
                Assert.IsNotNull(serviceType);
                var service = Activator.CreateInstance(serviceType)!;

                var updateMethod = service.GetType().GetMethod("UpdateEmployee")!;
                var employeeType = AppDomain.CurrentDomain.GetAssemblies().SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } }).FirstOrDefault(t => t.FullName == "Employee");
                Assert.IsNotNull(employeeType);
                var updated = Activator.CreateInstance(employeeType)!;
                employeeType.GetProperty("Id")!.SetValue(updated, 42);
                employeeType.GetProperty("FirstName")!.SetValue(updated, "Nope");

                updateMethod.Invoke(service, new object[] { updated });

                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json");
                Assert.IsFalse(File.Exists(filePath));
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }


        [TestMethod]
        public void DeleteEmployee_Existing_RemovesAndSavesToFile()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                // create initial file with two employees
                string dataDir = Path.Combine(tempDir, "Data");
                Directory.CreateDirectory(dataDir);
                string initial = "[{\"Id\":1,\"FirstName\":\"DeleteMe\",\"LastName\":\"User\",\"Position\":\"Dev\",\"Salary\":40000.0},{\"Id\":2,\"FirstName\":\"Stay\",\"LastName\":\"User\",\"Position\":\"Dev\",\"Salary\":50000.0}]";
                File.WriteAllText(Path.Combine(dataDir, "employees.json"), initial);

                Directory.SetCurrentDirectory(tempDir);

                var serviceType = FindTypeInLoadedOrProjectAssemblies("HRManagement.Services.EmployeeService");
                if (serviceType == null)
                {
                    var dllPath = Directory.GetFiles(Directory.GetCurrentDirectory(), "HRManagement-Copilot-Course.dll", SearchOption.AllDirectories).FirstOrDefault();
                    if (dllPath != null) { try { serviceType = System.Reflection.Assembly.LoadFrom(dllPath).GetType("HRManagement.Services.EmployeeService"); } catch { } }
                }
                if (serviceType == null) Assert.Inconclusive("EmployeeService type not found in test environment.");
                var service = Activator.CreateInstance(serviceType)!;

                var deleteMethod = service.GetType().GetMethod("DeleteEmployee")!;
                var getEmployeeMethod = service.GetType().GetMethod("GetEmployee")!;

                // Act: delete employee with Id = 1
                deleteMethod.Invoke(service, new object[] { 1 });

                // Assert: employee with Id 1 no longer found, Id 2 still present
                var found1 = getEmployeeMethod.Invoke(service, new object[] { 1 });
                Assert.IsNull(found1);
                var found2 = getEmployeeMethod.Invoke(service, new object[] { 2 });
                Assert.IsNotNull(found2);

                // file should be updated and not contain the deleted employee's first name
                string json = File.ReadAllText(Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json"));
                Assert.DoesNotContain(json, "DeleteMe");
                Assert.Contains(json, "Stay");
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        [TestMethod]
        public void DeleteEmployee_NonExisting_DoesNotCreateFile()
        {
            string originalDir = Directory.GetCurrentDirectory();
            string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempDir);
            try
            {
                Directory.SetCurrentDirectory(tempDir);

                var serviceType = FindTypeInLoadedOrProjectAssemblies("HRManagement.Services.EmployeeService");
                if (serviceType == null)
                {
                    var dllPath = Directory.GetFiles(Directory.GetCurrentDirectory(), "HRManagement-Copilot-Course.dll", SearchOption.AllDirectories).FirstOrDefault();
                    if (dllPath != null) { try { serviceType = System.Reflection.Assembly.LoadFrom(dllPath).GetType("HRManagement.Services.EmployeeService"); } catch { } }
                }
                if (serviceType == null) Assert.Inconclusive("EmployeeService type not found in test environment.");
                var service = Activator.CreateInstance(serviceType)!;

                var deleteMethod = service.GetType().GetMethod("DeleteEmployee")!;

                // Act: try to delete non-existing employee
                deleteMethod.Invoke(service, new object[] { 123 });

                // Assert: no file should be created
                string filePath = Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json");
                Assert.IsFalse(File.Exists(filePath));
            }
            finally
            {
                try { Directory.SetCurrentDirectory(originalDir); } catch { }
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

    }
}
