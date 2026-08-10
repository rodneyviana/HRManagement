using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace HRManagement.UnitTests
{
    /// <summary>
    /// Regression coverage for the routing defect where Program.cs called
    /// AddControllers() but never called MapControllers(), leaving every
    /// attribute-routed controller endpoint unreachable.
    /// </summary>
    [TestClass]
    public class ReportEndpointRoutingTests
    {
        private static WebApplicationFactory<Program> _factory = null!;

        [ClassInitialize]
        public static void ClassInitialize(TestContext context)
        {
            _factory = new WebApplicationFactory<Program>();
        }

        [ClassCleanup]
        public static void ClassCleanup()
        {
            _factory?.Dispose();
        }

        [TestMethod]
        public void PayrollReportEndpoint_IsRegisteredInRoutingTable()
        {
            var endpointDataSource = _factory.Services.GetRequiredService<EndpointDataSource>();

            var routePatterns = endpointDataSource.Endpoints
                .OfType<RouteEndpoint>()
                .Select(endpoint => endpoint.RoutePattern.RawText)
                .ToList();

            CollectionAssert.Contains(
                routePatterns,
                "api/Report/payroll/{employeeId}",
                "The ReportController payroll endpoint is not in the routing table. "
                    + "This means Program.cs is missing app.MapControllers().");
        }

        [TestMethod]
        public async Task PayrollReportEndpoint_WithNonNumericId_ReturnsBadRequestNotNotFound()
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync("/api/Report/payroll/not-an-int");

            // A 400 can only be produced by [ApiController] model binding AFTER the
            // endpoint was matched. A 404 here means the route was never mapped.
            Assert.AreNotEqual(
                HttpStatusCode.NotFound,
                response.StatusCode,
                "Received 404, which indicates app.MapControllers() is missing from Program.cs.");

            Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [TestMethod]
        public async Task TimeTrackingReportEndpoint_IsRegisteredInRoutingTable()
        {
            var endpointDataSource = _factory.Services.GetRequiredService<EndpointDataSource>();

            var routePatterns = endpointDataSource.Endpoints
                .OfType<RouteEndpoint>()
                .Select(endpoint => endpoint.RoutePattern.RawText)
                .ToList();

            CollectionAssert.Contains(routePatterns, "api/Report/time/{employeeId}");
        }

        [TestMethod]
        [DataRow("/")]
        [DataRow("/Privacy")]
        public async Task RazorPages_StillRespondSuccessfully(string url)
        {
            var client = _factory.CreateClient();

            var response = await client.GetAsync(url);

            Assert.AreEqual(
                HttpStatusCode.OK,
                response.StatusCode,
                $"Razor Page '{url}' regressed after adding app.MapControllers().");
        }
    }
}
