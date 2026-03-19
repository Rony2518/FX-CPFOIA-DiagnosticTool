using FX_CPFOIA_DiagnosticTool.Models;
using FX_CPFOIA_DiagnosticTool.Services;
using Microsoft.AspNetCore.Mvc;

namespace FX_CPFOIA_DiagnosticTool.Controllers;

public class DiagnosticController : Controller
{
    private readonly IConnectionResolverService _connectionResolver;
    private readonly IDiagnosticEngineService _diagnosticEngine;
    private readonly IQueryGeneratorService _queryGenerator;
    private readonly ILogger<DiagnosticController> _logger;

    public DiagnosticController(
        IConnectionResolverService connectionResolver,
        IDiagnosticEngineService diagnosticEngine,
        IQueryGeneratorService queryGenerator,
        ILogger<DiagnosticController> logger)
    {
        _connectionResolver = connectionResolver;
        _diagnosticEngine = diagnosticEngine;
        _queryGenerator = queryGenerator;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        ViewBag.Organizations = _connectionResolver.GetOrganizations();
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> Run(DiagnosticRequest request)
    {
        ViewBag.Organizations = _connectionResolver.GetOrganizations();

        if (string.IsNullOrWhiteSpace(request.Organization) ||
            string.IsNullOrWhiteSpace(request.Workspace) ||
            string.IsNullOrWhiteSpace(request.FxEntryId))
        {
            ViewBag.Error = "All fields are required.";
            return View("Index");
        }

        try
        {
            var connectionString = _connectionResolver.ResolveConnectionString(request.Organization, request.Workspace);
            var wsConfig = _connectionResolver.GetWorkspaceConfig(request.Organization, request.Workspace);
            var schema = wsConfig?.Schema ?? "f36oi5";

            _logger.LogInformation(
                "Running diagnostic for FX ID: {FxEntryId}, Org: {Org}, Workspace: {Workspace}",
                request.FxEntryId, request.Organization, request.Workspace);

            var result = await _diagnosticEngine.RunDiagnosticAsync(request.FxEntryId, connectionString, schema);
            result.ConnectionInfo = $"{request.Organization} / {request.Workspace}";

            // Generate fix queries for any issues found
            result.SuggestedFixes = _queryGenerator.GenerateFixes(result, schema);

            return View("Report", result);
        }
        catch (InvalidOperationException ex)
        {
            ViewBag.Error = ex.Message;
            return View("Index");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error running diagnostic");
            ViewBag.Error = $"An unexpected error occurred: {ex.Message}";
            return View("Index");
        }
    }
}
