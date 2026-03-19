using FX_CPFOIA_DiagnosticTool.Models;
using FX_CPFOIA_DiagnosticTool.Services;

var builder = WebApplication.CreateBuilder(args);

// Load org-workspace mapping configuration
builder.Configuration.AddJsonFile("Configuration/org-workspace-mapping.json", optional: false, reloadOnChange: true);
builder.Services.Configure<OrganizationWorkspaceConfig>(builder.Configuration);

// Register services
builder.Services.AddSingleton<IConnectionResolverService, ConnectionResolverService>();
builder.Services.AddScoped<IDiagnosticEngineService, DiagnosticEngineService>();
builder.Services.AddScoped<IQueryGeneratorService, QueryGeneratorService>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Diagnostic}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
