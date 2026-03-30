using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using YourAppNamespace.Data;
using Oracle.ManagedDataAccess.Client;

// Force Oracle 11g compatibility
OracleConfiguration.OracleDataSources.Add("ORCLXE",
    "(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.64.100)(PORT=1522))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=XE)))");
OracleConfiguration.OracleDataSources.Add("ORCLXE",
    "(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST=192.168.64.100)(PORT=1522))(CONNECT_DATA=(SERVER=DEDICATED)(SERVICE_NAME=XE)))");
OracleConfiguration.DisableOOB = true;
OracleConfiguration.TcpNoDelay = true;
var builder = WebApplication.CreateBuilder(args);

// Add MVC
builder.Services.AddControllersWithViews();

// Oracle DB helper
builder.Services.AddSingleton<OracleDbHelper>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    string connStr = config.GetConnectionString("OracleDb");
    return new OracleDbHelper(connStr);
});

// Connection test
try
{
    var config = builder.Configuration;
    string connStr = config.GetConnectionString("OracleDb");
    var testConn = new OracleConnection(connStr);
    testConn.Open();
    Console.WriteLine("✅ ORACLE CONNECTION SUCCESS");
    testConn.Close();
}
catch (Exception ex)
{
    Console.WriteLine($"❌ ORACLE FAILED: {ex.Message}");
    Console.WriteLine($"❌ INNER: {ex.InnerException?.Message}");
}

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "ticketShows",
    pattern: "Ticket/GetShowsByMovie",
    defaults: new { controller = "Ticket", action = "GetShowsByMovie" }
);

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.Run();