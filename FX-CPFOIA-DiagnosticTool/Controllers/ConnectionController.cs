using FX_CPFOIA_DiagnosticTool.Services;
using Microsoft.AspNetCore.Mvc;

namespace FX_CPFOIA_DiagnosticTool.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ConnectionController : ControllerBase
{
    private readonly IConnectionResolverService _connectionResolver;

    public ConnectionController(IConnectionResolverService connectionResolver)
    {
        _connectionResolver = connectionResolver;
    }

    [HttpGet("organizations")]
    public IActionResult GetOrganizations()
    {
        var orgs = _connectionResolver.GetOrganizations();
        return Ok(orgs);
    }

    [HttpGet("workspaces")]
    public IActionResult GetWorkspaces([FromQuery] string org)
    {
        if (string.IsNullOrWhiteSpace(org))
            return BadRequest("Organization is required.");

        var workspaces = _connectionResolver.GetWorkspaces(org);
        return Ok(workspaces);
    }

    [HttpPost("test")]
    public async Task<IActionResult> TestConnection([FromBody] ConnectionTestRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Organization) || string.IsNullOrWhiteSpace(request.Workspace))
            return BadRequest("Organization and Workspace are required.");

        try
        {
            var connectionString = _connectionResolver.ResolveConnectionString(request.Organization, request.Workspace);
            var success = await _connectionResolver.TestConnectionAsync(connectionString);
            return Ok(new { connected = success });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { connected = false, error = ex.Message });
        }
    }
}

public class ConnectionTestRequest
{
    public string Organization { get; set; } = string.Empty;
    public string Workspace { get; set; } = string.Empty;
}
