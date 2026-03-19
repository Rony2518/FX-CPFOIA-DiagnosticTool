namespace FX_CPFOIA_DiagnosticTool.Models;

public class OrganizationWorkspaceConfig
{
    public List<Organization> Organizations { get; set; } = [];
}

public class Organization
{
    public string Name { get; set; } = string.Empty;
    public List<Workspace> Workspaces { get; set; } = [];
}

public class Workspace
{
    public string Name { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 5432;
    public string Database { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Schema { get; set; } = "f36oi5";
}
