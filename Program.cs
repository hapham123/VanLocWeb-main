using System.IO;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using VanLocWeb.Data;

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// Database Configuration
var connectionString = Environment.GetEnvironmentVariable("DATABASE_URL");
bool useSqlite = false;

// Helper to convert postgres:// URI to Npgsql connection string
if (!string.IsNullOrEmpty(connectionString) && connectionString.StartsWith("postgres"))
{
    var uri = new Uri(connectionString);
    var userInfo = uri.UserInfo.Split(':');
    connectionString = $"Host={uri.Host};Port={uri.Port};Database={uri.AbsolutePath.TrimStart('/')};Username={userInfo[0]};Password={userInfo[1]};SSL Mode=Require;Trust Server Certificate=true";
}

if (string.IsNullOrEmpty(connectionString))
{
    connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
}

if (!string.IsNullOrEmpty(connectionString))
{
    try
    {
        // Verify Postgres is reachable.
        using var testConn = new NpgsqlConnection(connectionString);
        testConn.Open();
    }
    catch (Exception ex)
    {
        Console.WriteLine("PostgreSQL connection failed, falling back to a local SQLite database.");
        Console.WriteLine("PostgreSQL error: " + ex.Message);
        useSqlite = true;
    }
}

if (string.IsNullOrEmpty(connectionString) || useSqlite)
{
    var dbPath = Path.Combine(builder.Environment.ContentRootPath, "vanloc.db");
    Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
    connectionString = $"Data Source={dbPath}";
    Console.WriteLine($"Using SQLite database at: {dbPath}");
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlite(connectionString));
}
else
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));
}

builder.Services.AddScoped<VanLocWeb.Services.DataService>();
builder.Services.AddSingleton<VanLocWeb.Services.PdfService>();

// Add Authentication
builder.Services.AddAuthentication(Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
    });

builder.Services.AddAuthorization();

// Configure CORS
var allowedOrigins = Environment.GetEnvironmentVariable("ALLOWED_ORIGINS");
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        if (string.IsNullOrEmpty(allowedOrigins))
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
        else
        {
            var origins = allowedOrigins.Split(',', StringSplitOptions.RemoveEmptyEntries);
            policy.WithOrigins(origins)
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        }
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseCors(); // Place UseCors between UseRouting and UseAuthorization
app.UseMiddleware<VanLocWeb.Middleware.VisitTrackerMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Initialize Database
using (var scope = app.Services.CreateScope())
{
    try
    {
        var dataService = scope.ServiceProvider.GetRequiredService<VanLocWeb.Services.DataService>();
        dataService.InitializeDatabase();
    }
    catch (Exception ex)
    {
        // Log error but allow app to start so user can still see local changes
        Console.WriteLine("Database initialization failed: " + ex.Message);
        Console.WriteLine("This is expected if you don't have PostgreSQL installed locally. The app will still start.");
    }
}

app.Run();


