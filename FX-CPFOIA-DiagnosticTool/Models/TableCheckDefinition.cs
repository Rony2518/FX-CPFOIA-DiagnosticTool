namespace FX_CPFOIA_DiagnosticTool.Models;

public class TableCheckDefinition
{
    public string TableName { get; set; } = string.Empty;
    public string ForeignKeyColumn { get; set; } = string.Empty;
    public List<string> RequiredFields { get; set; } = [];
    public bool IsMasterTable { get; set; }
    public string Description { get; set; } = string.Empty;
}
