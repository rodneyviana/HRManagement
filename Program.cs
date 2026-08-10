using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using HRManagement.Data;
using HRManagement.Services;

var builder = WebApplication.CreateBuilder(args);

string connectionString = builder.Configuration.GetConnectionString("HRManagement")
    ?? throw new InvalidOperationException(
        "Connection string 'HRManagement' was not found. Set it in appsettings.json, " +
        "user secrets, or the ConnectionStrings__HRManagement environment variable.");

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddControllers();
builder.Services.AddDbContext<HrDbContext>(options =>
    options.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddSingleton<PayrollService>();
builder.Services.AddScoped<TimeTrackingService>();

var app = builder.Build();

// In Azure the schema is applied out-of-band with `dotnet ef database update` so the
// app's managed identity only needs db_datareader/db_datawriter. Locally the default is
// true so a fresh clone still creates and seeds its database automatically.
bool runMigrationsAtStartup = builder.Configuration.GetValue(
    "HRManagement:RunMigrationsAtStartup",
    app.Environment.IsDevelopment());

DatabaseInitializer.Initialize(app.Services, app.Environment, runMigrationsAtStartup);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();
app.Run();

