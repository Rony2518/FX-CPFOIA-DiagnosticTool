using Dapper;
using FX_CPFOIA_DiagnosticTool.Models;
using Npgsql;

namespace FX_CPFOIA_DiagnosticTool.Services;

public interface IDiagnosticEngineService
{
    List<TableCheckDefinition> GetTableDefinitions();
    Task<DiagnosticResult> RunDiagnosticAsync(string fxEntryId, string connectionString, string schema = "f36oi5");
}

public class DiagnosticEngineService : IDiagnosticEngineService
{
    private readonly ILogger<DiagnosticEngineService> _logger;

    private static readonly List<TableCheckDefinition> TableDefinitions =
    [
        new()
        {
            TableName = "t_f36oi5_foiarequest",
            ForeignKeyColumn = "c_fx_requestid",
            RequiredFields = ["c_requestid", "c_trackingnumber", "c_requesttypeid", "c_createddate", "c_statusid"],
            IsMasterTable = true,
            Description = "FOIA Request (Master)"
        },
        new()
        {
            TableName = "t_f36oi5_foiarequeststatus",
            ForeignKeyColumn = "c_fx_requestid",
            RequiredFields = ["c_statusid", "c_statusdate", "c_assignedto"],
            Description = "Request Status History"
        },
        new()
        {
            TableName = "t_f36oi5_foiarequestdelivery",
            ForeignKeyColumn = "c_fx_requestid",
            RequiredFields = ["c_deliverymethodid", "c_deliverydate"],
            Description = "Request Delivery"
        },
        new()
        {
            TableName = "t_f36oi5_paymentlog",
            ForeignKeyColumn = "c_fx_requestid",
            RequiredFields = ["c_amount", "c_paymentdate", "c_paymentmethodid"],
            Description = "Payment / Transaction Log"
        },
        new()
        {
            TableName = "t_f36oi5_correspondence",
            ForeignKeyColumn = "c_fx_requestid",
            RequiredFields = ["c_subject", "c_correspondencedate", "c_correspondencetypeid"],
            Description = "Correspondence"
        }
    ];

    public DiagnosticEngineService(ILogger<DiagnosticEngineService> logger)
    {
        _logger = logger;
    }

    public List<TableCheckDefinition> GetTableDefinitions() => TableDefinitions;

    public async Task<DiagnosticResult> RunDiagnosticAsync(string fxEntryId, string connectionString, string schema = "f36oi5")
    {
        var result = new DiagnosticResult
        {
            FxEntryId = fxEntryId,
            DiagnosticRunTime = DateTime.UtcNow
        };

        try
        {
            await using var connection = new NpgsqlConnection(connectionString);
            await connection.OpenAsync();

            // Check master table first
            var masterDef = TableDefinitions.First(t => t.IsMasterTable);
            var masterCheck = await CheckTableAsync(connection, masterDef, fxEntryId, schema);
            result.TableChecks.Add(masterCheck);

            if (masterCheck.Status == CheckStatus.Missing)
            {
                result.MasterRecordFound = false;
                result.ErrorMessage = $"Master record not found in {masterDef.TableName} for FX ID '{fxEntryId}'.";

                // Still check other tables to show full picture
                foreach (var tableDef in TableDefinitions.Where(t => !t.IsMasterTable))
                {
                    var check = await CheckTableAsync(connection, tableDef, fxEntryId, schema);
                    result.TableChecks.Add(check);
                }

                return result;
            }

            result.MasterRecordFound = true;
            result.MasterRecord = masterCheck.RecordData ?? [];

            // Check all dependent tables
            foreach (var tableDef in TableDefinitions.Where(t => !t.IsMasterTable))
            {
                var check = await CheckTableAsync(connection, tableDef, fxEntryId, schema);
                result.TableChecks.Add(check);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Diagnostic failed for FX Entry ID: {FxEntryId}", fxEntryId);
            result.ErrorMessage = $"Diagnostic failed: {ex.Message}";
        }

        return result;
    }

    private async Task<TableCheckResult> CheckTableAsync(
        NpgsqlConnection connection,
        TableCheckDefinition tableDef,
        string fxEntryId,
        string schema)
    {
        var checkResult = new TableCheckResult
        {
            TableName = tableDef.TableName
        };

        try
        {
            var qualifiedTable = $"{schema}.{tableDef.TableName}";
            var sql = $"SELECT * FROM {qualifiedTable} WHERE {tableDef.ForeignKeyColumn} = @FxId LIMIT 1";

            var row = (await connection.QueryAsync(sql, new { FxId = fxEntryId })).FirstOrDefault();

            if (row == null)
            {
                checkResult.Status = CheckStatus.Missing;
                checkResult.IssueDescription = $"No record found in {tableDef.TableName} for FX ID '{fxEntryId}'.";
                return checkResult;
            }

            // Convert dynamic row to dictionary
            var rowDict = ((IDictionary<string, object>)row)
                .ToDictionary(kv => kv.Key, kv => (object?)kv.Value);
            checkResult.RecordData = rowDict;

            // Check required fields for null values
            var nullFields = tableDef.RequiredFields
                .Where(field => rowDict.TryGetValue(field, out var val) && val is null or DBNull)
                .ToList();

            var missingColumns = tableDef.RequiredFields
                .Where(field => !rowDict.ContainsKey(field))
                .ToList();

            checkResult.MissingFields = [.. nullFields, .. missingColumns];

            if (checkResult.MissingFields.Count > 0)
            {
                checkResult.Status = CheckStatus.Incomplete;
                checkResult.IssueDescription = $"Entry exists but fields are null or missing: {string.Join(", ", checkResult.MissingFields)}";
            }
            else
            {
                checkResult.Status = CheckStatus.OK;
                checkResult.IssueDescription = "Entry exists and all required fields are valid.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error checking table {Table}", tableDef.TableName);
            checkResult.Status = CheckStatus.Missing;
            checkResult.IssueDescription = $"Error querying table: {ex.Message}";
        }

        return checkResult;
    }
}
