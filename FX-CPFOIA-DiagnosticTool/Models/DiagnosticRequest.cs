namespace FX_CPFOIA_DiagnosticTool.Models;

public class DiagnosticRequest
{
    public string Organization { get; set; } = string.Empty;
    public string Workspace { get; set; } = string.Empty;
    public string FxEntryId { get; set; } = string.Empty;
}
