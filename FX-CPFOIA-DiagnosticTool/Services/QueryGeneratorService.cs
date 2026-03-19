using FX_CPFOIA_DiagnosticTool.Models;
using System.Text;

namespace FX_CPFOIA_DiagnosticTool.Services;

public interface IQueryGeneratorService
{
    List<SuggestedFix> GenerateFixes(DiagnosticResult result, string schema = "f36oi5");
}

public class QueryGeneratorService : IQueryGeneratorService
{
    private readonly IDiagnosticEngineService _diagnosticEngine;

    public QueryGeneratorService(IDiagnosticEngineService diagnosticEngine)
    {
        _diagnosticEngine = diagnosticEngine;
    }

    public List<SuggestedFix> GenerateFixes(DiagnosticResult result, string schema = "f36oi5")
    {
        var fixes = new List<SuggestedFix>();
        var tableDefinitions = _diagnosticEngine.GetTableDefinitions();

        foreach (var check in result.TableChecks)
        {
            var tableDef = tableDefinitions.FirstOrDefault(t => t.TableName == check.TableName);
            if (tableDef == null) continue;

            switch (check.Status)
            {
                case CheckStatus.Missing:
                    fixes.Add(GenerateInsertFix(check, tableDef, result, schema));
                    break;
                case CheckStatus.Incomplete:
                    fixes.Add(GenerateUpdateFix(check, tableDef, result, schema));
                    break;
            }
        }

        return fixes;
    }

    private static SuggestedFix GenerateInsertFix(
        TableCheckResult check,
        TableCheckDefinition tableDef,
        DiagnosticResult result,
        string schema)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"-- Suggested Fix: {tableDef.TableName} (Missing Entry)");
        sb.AppendLine($"-- Description: {tableDef.Description}");
        sb.AppendLine($"-- FX Entry ID: {result.FxEntryId}");
        sb.AppendLine();

        var columns = new List<string> { tableDef.ForeignKeyColumn };
        var values = new List<string> { FormatSqlValue(result.FxEntryId) };

        foreach (var field in tableDef.RequiredFields)
        {
            columns.Add(field);

            // Try to pull value from master record
            if (result.MasterRecord.TryGetValue(field, out var masterVal) && masterVal is not null and not DBNull)
            {
                values.Add(FormatSqlValue(masterVal));
            }
            else
            {
                values.Add($"'<TODO:{field}>'");
            }
        }

        sb.AppendLine($"INSERT INTO {schema}.{tableDef.TableName}");
        sb.AppendLine($"  ({string.Join(", ", columns)})");
        sb.AppendLine($"VALUES");
        sb.AppendLine($"  ({string.Join(", ", values)});");

        return new SuggestedFix
        {
            TableName = tableDef.TableName,
            FixType = FixType.Insert,
            SqlQuery = sb.ToString(),
            Description = $"Insert missing record into {tableDef.TableName}"
        };
    }

    private static SuggestedFix GenerateUpdateFix(
        TableCheckResult check,
        TableCheckDefinition tableDef,
        DiagnosticResult result,
        string schema)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"-- Suggested Fix: {tableDef.TableName} (Incomplete Entry)");
        sb.AppendLine($"-- Description: {tableDef.Description}");
        sb.AppendLine($"-- Null/Missing fields: {string.Join(", ", check.MissingFields)}");
        sb.AppendLine($"-- FX Entry ID: {result.FxEntryId}");
        sb.AppendLine();

        var setClauses = new List<string>();

        foreach (var field in check.MissingFields)
        {
            if (result.MasterRecord.TryGetValue(field, out var masterVal) && masterVal is not null and not DBNull)
            {
                setClauses.Add($"  {field} = {FormatSqlValue(masterVal)}");
            }
            else
            {
                setClauses.Add($"  {field} = '<TODO:{field}>'");
            }
        }

        sb.AppendLine($"UPDATE {schema}.{tableDef.TableName}");
        sb.AppendLine($"SET");
        sb.AppendLine(string.Join(",\n", setClauses));
        sb.AppendLine($"WHERE {tableDef.ForeignKeyColumn} = {FormatSqlValue(result.FxEntryId)};");

        return new SuggestedFix
        {
            TableName = tableDef.TableName,
            FixType = FixType.Update,
            SqlQuery = sb.ToString(),
            Description = $"Update incomplete fields in {tableDef.TableName}: {string.Join(", ", check.MissingFields)}"
        };
    }

    private static string FormatSqlValue(object value)
    {
        return value switch
        {
            null or DBNull => "NULL",
            string s => $"'{s.Replace("'", "''")}'",
            DateTime dt => $"'{dt:yyyy-MM-dd HH:mm:ss}'",
            DateTimeOffset dto => $"'{dto:yyyy-MM-dd HH:mm:ss zzz}'",
            bool b => b ? "TRUE" : "FALSE",
            decimal or double or float or int or long => value.ToString()!,
            _ => $"'{value.ToString()?.Replace("'", "''")}'"
        };
    }
}
