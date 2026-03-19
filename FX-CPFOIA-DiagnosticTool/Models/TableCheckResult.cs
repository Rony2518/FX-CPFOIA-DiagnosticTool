namespace FX_CPFOIA_DiagnosticTool.Models;

public enum CheckStatus
{
    OK,
    Missing,
    Incomplete
}

public class TableCheckResult
{
    public string TableName { get; set; } = string.Empty;
    public CheckStatus Status { get; set; }
    public List<string> MissingFields { get; set; } = [];
    public string IssueDescription { get; set; } = string.Empty;
    public Dictionary<string, object?>? RecordData { get; set; }
}
