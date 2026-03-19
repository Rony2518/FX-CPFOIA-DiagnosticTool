namespace FX_CPFOIA_DiagnosticTool.Models;

public enum FixType
{
    Insert,
    Update
}

public class SuggestedFix
{
    public string TableName { get; set; } = string.Empty;
    public FixType FixType { get; set; }
    public string SqlQuery { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
