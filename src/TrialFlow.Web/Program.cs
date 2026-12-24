using Microsoft.EntityFrameworkCore;
using TrialFlow.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Configure SQLite database.
var databasePath = Path.Combine(
    builder.Environment.ContentRootPath,
    "App_Data",
    "trialflow.db");

Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);

builder.Services.AddDbContext<TrialFlowDbContext>(options =>
    options.UseSqlite($"Data Source={databasePath}"));

// Register Razor Pages.
builder.Services.AddRazorPages();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();

app.Run();
