using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HRManagement.UnitTests.Pages.Reports
{
    [TestClass]
    public class PayrollModelTests
    {
        private static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                try
                {
                    var byFull = asm.GetType(name, false);
                    if (byFull != null) return byFull;
                    var types = asm.GetTypes();
                    foreach (var t in types)
                    {
                        if (t.FullName == name || t.Name == name) return t;
                    }
                }
                catch
                {
                    // ignore
                }
            }

            // Try loading assemblies from base directory
            var baseDir = AppContext.BaseDirectory;
            foreach (var dll in Directory.GetFiles(baseDir, "*.dll"))
            {
                try
                {
                    var nm = Path.GetFileNameWithoutExtension(dll);
                    if (AppDomain.CurrentDomain.GetAssemblies().Any(a => string.Equals(a.GetName().Name, nm, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    var asm = Assembly.LoadFrom(dll);
                    var byFull = asm.GetType(name, false);
                    if (byFull != null) return byFull;
                    foreach (var t in asm.GetTypes())
                    {
                        if (t.FullName == name || t.Name == name) return t;
                    }
                }
                catch
                {
                    // ignore load failures
                }
            }

            throw new InvalidOperationException($"Type {name} not found in loaded assemblies.");
        }

        private static object CreateInstance(Type t)
        {
            return Activator.CreateInstance(t) ?? throw new InvalidOperationException($"Could not create instance of {t.FullName}");
        }

        [TestMethod]
        public void PayrollModel_Constructor_InitializesProperties()
        {
            // Arrange & Act
            var payrollServiceType = FindType("PayrollService");
            var employeeServiceType = FindType("HRManagement.Services.EmployeeService");

            var payrollService = CreateInstance(payrollServiceType);
            var employeeService = CreateInstance(employeeServiceType);

            var payrollModelType = FindType("HRManagement.Pages.Reports.PayrollModel");
            var ctor = payrollModelType.GetConstructor(new[] { payrollServiceType, employeeServiceType });
            Assert.IsNotNull(ctor, "Constructor not found");

            var model = ctor.Invoke(new[] { payrollService, employeeService });

            // Assert
            Assert.IsNotNull(model);
            var payrollProp = payrollModelType.GetProperty("Payroll");
            var employeeIdProp = payrollModelType.GetProperty("EmployeeId");
            var employeesProp = payrollModelType.GetProperty("Employees");

            Assert.IsNotNull(payrollProp);
            Assert.IsNotNull(employeeIdProp);
            Assert.IsNotNull(employeesProp);

            Assert.IsNull(payrollProp.GetValue(model));
            Assert.IsNull(employeeIdProp.GetValue(model));
            Assert.IsEmpty((System.Collections.IEnumerable)employeesProp.GetValue(model)!);
        }

        [TestMethod]
        public void OnGet_NoEmployeeId_PopulatesEmployeesAndLeavesPayrollNull()
        {
            // Arrange
            var dataDir = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            var filePath = Path.Combine(dataDir, "employees.json");
            if (File.Exists(filePath)) File.Delete(filePath);
            if (Directory.Exists(dataDir))
            {
                try { Directory.Delete(dataDir, true); } catch { }
            }

            var payrollServiceType = FindType("PayrollService");
            var employeeServiceType = FindType("HRManagement.Services.EmployeeService");
            var payrollModelType = FindType("HRManagement.Pages.Reports.PayrollModel");

            var payrollService = CreateInstance(payrollServiceType);
            var employeeService = CreateInstance(employeeServiceType);
            var ctor = payrollModelType.GetConstructor(new[] { payrollServiceType, employeeServiceType });
            var model = ctor.Invoke(new[] { payrollService, employeeService });

            // Act
            var onGet = payrollModelType.GetMethod("OnGet");
            onGet.Invoke(model, new object[] { null });

            // Assert
            var employees = employeesValue(model, payrollModelType);
            Assert.IsNotNull(employees);
            Assert.AreEqual(0, employees.Count);

            var payrollProp = payrollModelType.GetProperty("Payroll");
            var employeeIdProp = payrollModelType.GetProperty("EmployeeId");
            Assert.IsNull(payrollProp.GetValue(model));
            Assert.IsNull(employeeIdProp.GetValue(model));

            static IList employeesValue(object modelObj, Type modelType)
            {
                var prop = modelType.GetProperty("Employees");
                var val = prop.GetValue(modelObj) as IList;
                return val ?? new List<object>();
            }
        }

        [TestMethod]
        public void OnGet_WithEmployeeIdNotFound_SetsEmployeesAndPayrollNull()
        {
            // Arrange
            var dataDir = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            Directory.CreateDirectory(dataDir);
            var filePath = Path.Combine(dataDir, "employees.json");
            File.WriteAllText(filePath, "[]");

            try
            {
                var payrollServiceType = FindType("PayrollService");
                var employeeServiceType = FindType("HRManagement.Services.EmployeeService");
                var payrollModelType = FindType("HRManagement.Pages.Reports.PayrollModel");

                var payrollService = CreateInstance(payrollServiceType);
                var employeeService = CreateInstance(employeeServiceType);
                var ctor = payrollModelType.GetConstructor(new[] { payrollServiceType, employeeServiceType });
                var model = ctor.Invoke(new[] { payrollService, employeeService });

                // Act
                var onGet = payrollModelType.GetMethod("OnGet");
                onGet.Invoke(model, new object[] { 42 });

                // Assert
                var employees = payrollModelType.GetProperty("Employees").GetValue(model) as IList;
                Assert.IsNotNull(employees);
                Assert.AreEqual(0, employees.Count);

                var payrollProp = payrollModelType.GetProperty("Payroll");
                var employeeIdProp = payrollModelType.GetProperty("EmployeeId");
                Assert.IsNull(payrollProp.GetValue(model));
                Assert.AreEqual(42, employeeIdProp.GetValue(model));
            }
            finally
            {
                try { File.Delete(filePath); } catch { }
                try { Directory.Delete(dataDir); } catch { }
            }
        }

        [TestMethod]
        public void OnGet_WithEmployeeIdFound_ComputesPayrollCorrectly()
        {
            // Arrange
            var dataDir = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            Directory.CreateDirectory(dataDir);
            var filePath = Path.Combine(dataDir, "employees.json");
            var json = "[ { \"Id\": 1, \"FirstName\": \"Jane\", \"LastName\": \"Doe\", \"Position\": \"Engineer\", \"Salary\": 1234.56 } ]";
            File.WriteAllText(filePath, json);

            try
            {
                var payrollServiceType = FindType("PayrollService");
                var employeeServiceType = FindType("HRManagement.Services.EmployeeService");
                var payrollModelType = FindType("HRManagement.Pages.Reports.PayrollModel");

                var payrollService = CreateInstance(payrollServiceType);
                var employeeService = CreateInstance(employeeServiceType);
                var ctor = payrollModelType.GetConstructor(new[] { payrollServiceType, employeeServiceType });
                var model = ctor.Invoke(new[] { payrollService, employeeService });

                // Act
                var onGet = payrollModelType.GetMethod("OnGet");
                onGet.Invoke(model, new object[] { 1 });

                // Assert
                var employees = payrollModelType.GetProperty("Employees").GetValue(model) as IList;
                Assert.IsNotNull(employees);
                Assert.AreEqual(1, employees.Count);

                var employeeIdProp = payrollModelType.GetProperty("EmployeeId");
                Assert.AreEqual(1, employeeIdProp.GetValue(model));

                var payrollProp = payrollModelType.GetProperty("Payroll");
                var payrollVal = payrollProp.GetValue(model);
                Assert.IsNotNull(payrollVal);

                var payrollType = payrollVal.GetType();
                var empId = (int)payrollType.GetProperty("EmployeeId").GetValue(payrollVal);
                var baseSalary = (decimal)payrollType.GetProperty("BaseSalary").GetValue(payrollVal);
                var bonus = (decimal)payrollType.GetProperty("Bonus").GetValue(payrollVal);
                var tax = (decimal)payrollType.GetProperty("Tax").GetValue(payrollVal);
                var net = (decimal)payrollType.GetProperty("NetSalary").GetValue(payrollVal);

                Assert.AreEqual(1, empId);
                Assert.AreEqual(1234.56m, baseSalary);
                Assert.AreEqual(1234.56m * 0.1m, bonus);
                Assert.AreEqual(1234.56m * 0.2m, tax);
                Assert.AreEqual(baseSalary + bonus - tax, net);

                var expectedNet = 1234.56m + (1234.56m * 0.1m) - (1234.56m * 0.2m);
                Assert.AreEqual(expectedNet, net);
            }
            finally
            {
                try { File.Delete(filePath); } catch { }
                try { Directory.Delete(dataDir); } catch { }
            }
        }
    }
}
