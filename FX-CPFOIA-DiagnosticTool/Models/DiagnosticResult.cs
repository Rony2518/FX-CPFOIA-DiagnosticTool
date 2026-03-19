namespace FX_CPFOIA_DiagnosticTool.Models;

public class DiagnosticResult
{
    public string FxEntryId { get; set; } = string.Empty;
    public bool MasterRecordFound { get; set; }
    public Dictionary<string, object?> MasterRecord { get; set; } = [];
    public List<TableCheckResult> TableChecks { get; set; } = [];
    public List<SuggestedFix> SuggestedFixes { get; set; } = [];
    public DateTime DiagnosticRunTime { get; set; } = DateTime.UtcNow;
    public string ConnectionInfo { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
}
