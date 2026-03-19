using FX_CPFOIA_DiagnosticTool.Models;
using Microsoft.Extensions.Options;
using Npgsql;

namespace FX_CPFOIA_DiagnosticTool.Services;

public interface IConnectionResolverService
{
    List<string> GetOrganizations();
    List<string> GetWorkspaces(string organization);
    string ResolveConnectionString(string organization, string workspace);
    Workspace? GetWorkspaceConfig(string organization, string workspace);
    Task<bool> TestConnectionAsync(string connectionString);
}

public class ConnectionResolverService : IConnectionResolverService
{
    private readonly OrganizationWorkspaceConfig _config;
    private readonly ILogger<ConnectionResolverService> _logger;

    public ConnectionResolverService(
        IOptions<OrganizationWorkspaceConfig> config,
        ILogger<ConnectionResolverService> logger)
    {
        _config = config.Value;
        _logger = logger;
    }

    public List<string> GetOrganizations()
    {
        return _config.Organizations.Select(o => o.Name).ToList();
    }

    public List<string> GetWorkspaces(string organization)
    {
        var org = _config.Organizations
            .FirstOrDefault(o => o.Name.Equals(organization, StringComparison.OrdinalIgnoreCase));

        return org?.Workspaces.Select(w => w.Name).ToList() ?? [];
    }

    public Workspace? GetWorkspaceConfig(string organization, string workspace)
    {
        var org = _config.Organizations
            .FirstOrDefault(o => o.Name.Equals(organization, StringComparison.OrdinalIgnoreCase));

        return org?.Workspaces
            .FirstOrDefault(w => w.Name.Equals(workspace, StringComparison.OrdinalIgnoreCase));
    }

    public string ResolveConnectionString(string organization, string workspace)
    {
        var ws = GetWorkspaceConfig(organization, workspace)
            ?? throw new InvalidOperationException(
                $"No configuration found for Organization='{organization}', Workspace='{workspace}'.");

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = ws.Host,
            Port = ws.Port,
            Database = ws.Database,
            Username = ws.Username,
            Password = ws.Password,
            SslMode = SslMode.Prefer,
            Timeout = 10,
            CommandTimeout = 30
        };

        return builder.ConnectionString;
    }

    public async Task<bool> TestConnectionAsync(string connectionString)
    {
        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();
            await using var cmd = new NpgsqlCommand("SELECT 1", connection);
            await cmd.ExecuteScalarAsync();
            _logger.LogInformation("Connection test succeeded");
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Connection test failed");
            return false;
        }
    }
}
