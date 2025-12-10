using Innova.ChatbotService.Core.Abstracts;
using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Core.Models;
using Innova.ChatbotService.Infrastructure.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using OpenAI.Chat;
using System.Data.SqlClient;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dapper;

namespace Rag.Pipelines;

// ChatPipeline extended to keep all existing logic AND add two SQL tools:
//  - GenerateSql (model *returns* the SQL in its function call arguments)
//  - ExecuteSql  (executes provided SELECT SQL against DB via ISqlExecutor)
// The pipeline still supports the existing SearchDocsTool tool and RAG flow.

public class ChatPipeline2 : BaseService, IChatPipeline
{
    private readonly ChatClient _chat;
    private readonly SearchDocsTool _searchDocsTool;
    private readonly ISqlExecutor _sqlExecutor; // injected executor for running safe SELECT queries

    public ChatPipeline2(ChatClient chat, SearchDocsTool searchDocsTool, ISqlExecutor sqlExecutor)
    {
        _chat = chat;
        _searchDocsTool = searchDocsTool;
        _sqlExecutor = sqlExecutor;
    }

    public async Task<ServiceResult<string>> MessageAsync(ChatModel chatModel, CancellationToken ct = default)
    {
        // Function tool for semantic search (existing behavior)
        var searchTool = ChatTool.CreateFunctionTool(
               functionName: nameof(SearchDocsTool),
               functionDescription: "Semantic vector search over the knowledge base. Returns relevant passages for the user's query.",
               functionParameters: BinaryData.FromBytes(
                   """
                {
                  "type":"object",
                  "properties":{
                    "query":{"type":"string","description":"User question to search for"},
                    "topK":{"type":"integer","minimum":1,"maximum":20},
                    "minScore":{"type":"number","minimum":-1,"maximum":1}
                  },
                  "required":["query"],
                  "additionalProperties": false
                }
                """u8.ToArray()
               )
           );

        // Function tool for SQL generation. The model is expected to *return* the SQL text in this function call.
        var generateSqlTool = ChatTool.CreateFunctionTool(
            functionName: "GenerateSql",
            functionDescription: @"
                Generate a read-only SQL SELECT query based on the user's natural language request.

                GLOBAL RULES:
                - ALWAYS begin the query with: SELECT TOP 10 ...
                - NEVER use SELECT *
                - NEVER exceed TOP 10 unless the user explicitly asks for more.
                - ONLY SELECT queries are allowed.
                - The list of allowed columns and filtering rules MUST come from the domain documents
                  returned by SearchDocsTool (not from assumptions).

                Return JSON with property 'sql' containing the final SQL string.
            ",
            functionParameters: BinaryData.FromString(
                """
                {
                    "type":"object",
                    "properties":{
                        "query":{"type":"string"},
                        "sql":{"type":"string"}
                    },
                    "required":["query"],
                    "additionalProperties": false
                }
                """
            )
        );


        // Function tool for executing SQL.
        var executeSqlTool = ChatTool.CreateFunctionTool(
            functionName: "ExecuteSql",
            functionDescription: "Execute a safe, read-only SQL SELECT query and return results as compact JSON { rows: [...] }. Only SELECT is allowed.",
            functionParameters: BinaryData.FromString(
                """
                {
                  "type":"object",
                  "properties":{
                    "sql":{"type":"string"}
                  },
                  "required":["sql"],
                  "additionalProperties": false
                }
                """
            )
        );


        var messages = new List<ChatMessage>
            {
               new SystemChatMessage(
                    "You are a retrieval-augmented assistant with SQL generation capabilities. "

                    + "1. ALWAYS first call SearchDocsTool to retrieve domain rules, schemas, "
                    + "   and formatting instructions relevant to the user's question. "

                    + "2. If SearchDocsTool returns useful domain documents, use them directly "
                    + "   to answer the question without SQL unless the user explicitly asks "
                    + "   for database data. "

                    + "3. If SearchDocsTool returns no results OR if the question requires "
                    + "   database-backed data retrieval, you MUST call GenerateSql. "

                    + "4. SQL RULES (global): "
                    + "   - Query MUST start with SELECT TOP 10 ..."
                    + "   - NEVER use SELECT * "
                    + "   - NEVER exceed TOP 10 unless user explicitly requests otherwise "
                    + "   - Allowed columns & filters MUST come from retrieved domain documents "
                    + "     (schema, rules, allowed fields). Do NOT guess column names. "

                    + "5. After generating SQL via GenerateSql, call ExecuteSql. "

                    + "6. Never hallucinate. If uncertain, call SearchDocsTool or GenerateSql. "
                    + "7. Do NOT include citations or refer to RAG sources."
                    ),
                new UserChatMessage(chatModel.Message),
            };

        var options = new ChatCompletionOptions { Tools = { searchTool, generateSqlTool, executeSqlTool } };

        List<(int Ordinal, string Source, double Score)> lastHits = new();

        bool requiresAction;
        do
        {
            requiresAction = false;
            var completionResult = await _chat.CompleteChatAsync(messages, options, ct);
            var completion = completionResult.Value ?? completionResult;
            if (completion == null)
                return Error<string>("No completion result.");

            switch (completion.FinishReason)
            {
                case ChatFinishReason.Stop:
                    messages.Add(new AssistantChatMessage(completion));
                    var reply =
                        completion.Content != null && completion.Content.Count > 0
                            ? completion.Content[0].Text
                            : string.Empty;
                    return Succeed(reply);

                case ChatFinishReason.ToolCalls:
                    messages.Add(new AssistantChatMessage(completion));
                    if (completion.ToolCalls != null)
                    {
                        foreach (var call in completion.ToolCalls)
                            await HandleToolCall(call, chatModel, messages, ct, lastHits);
                    }
                    requiresAction = true;
                    break;
                default:
                    throw new NotImplementedException(completion.FinishReason.ToString());
            }
        } while (requiresAction);

        return Error<string>("Unexpected exit from chat loop.");
    }

    private List<(int, string, double)> ParseHits(string resultJson)
    {
        var hits = new List<(int, string, double)>();
        try
        {
            using var resultDoc = JsonDocument.Parse(resultJson);
            hits = resultDoc
                .RootElement.GetProperty("hits")
                .EnumerateArray()
                .Select(h =>
                    (
                        Ordinal: h.GetProperty("ordinal").GetInt32(),
                        Source: h.GetProperty("source").GetString() ?? "(unknown)",
                        Score: h.GetProperty("score").GetDouble()
                    )
                )
                .ToList();
        }
        catch
        { /* ignore parse errors */ }
        return hits;
    }

    private string BuildCitations(List<(int Ordinal, string Source, double Score)> hits)
    {
        if (hits.Count == 0)
            return string.Empty;
        return "\n\nSources:\n"
            + string.Join(
                "\n",
                hits.Select(h => $"[#${h.Ordinal}] {h.Source} (score={h.Score:0.000})")
            );
    }

    private async Task HandleToolCall(
        ChatToolCall call,
        ChatModel chatModel,
        List<ChatMessage> messages,
        CancellationToken ct,
        List<(int Ordinal, string Source, double Score)> lastHits
    )
    {
        switch (call.FunctionName)
        {
            case nameof(SearchDocsTool):
                {
                    string argJson = call.FunctionArguments.ToString();
                    using (var doc = JsonDocument.Parse(argJson))
                    {
                        var root = doc.RootElement;
                        string query = root.TryGetProperty("query", out var q)
                            ? q.GetString() ?? ""
                            : "";
                        int? topK = root.TryGetProperty("topK", out var tk)
                            ? tk.GetInt32()
                            : chatModel.TopK;
                        float? minScore = root.TryGetProperty("minScore", out var ms)
                            ? (float?)ms.GetDouble()
                            : chatModel.MinScore;

                        string resultJson = await _searchDocsTool.InvokeAsync(query, topK, minScore, ct);
                        lastHits.Clear();
                        lastHits.AddRange(ParseHits(resultJson));
                        messages.Add(
                            new ToolChatMessage(
                                call.Id,
                                [ChatMessageContentPart.CreateTextPart(resultJson)]
                            )
                        );
                    }
                    break;
                }

            case "GenerateSql":
                {
                    // Expect the model to include generated SQL in its function arguments (property 'sql').
                    // We simply echo the function call result back to the model as the tool output.
                    string argJson = call.FunctionArguments.ToString();
                    // Basic safety: parse and ensure sql property exists if present.
                    string returnedSql = null;
                    try
                    {
                        using var doc = JsonDocument.Parse(argJson);
                        var root = doc.RootElement;
                        if (root.TryGetProperty("sql", out var sqlProp))
                        {
                            returnedSql = sqlProp.GetString();
                        }
                        else if (root.TryGetProperty("query", out var q))
                        {
                            // If the model only echoed the user's NL query, we will pass the NLP string through
                            // so the model has a chance to produce SQL in a subsequent step. This preserves the
                            // flow where the model is responsible for generating SQL.
                            returnedSql = null; // leave null; still send back the raw args so the model can react.
                        }
                    }
                    catch
                    {
                        // ignore
                    }

                    // Return the raw function arguments as the tool response so the model can inspect it.
                    messages.Add(
                        new ToolChatMessage(
                            call.Id,
                            [ChatMessageContentPart.CreateTextPart(argJson)]
                        )
                    );

                    break;
                }

            case "ExecuteSql":
                {
                    // Execute the provided SQL and return results as JSON
                    string argJson = call.FunctionArguments.ToString();
                    string sql = string.Empty;
                    try
                    {
                        using var doc = JsonDocument.Parse(argJson);
                        var root = doc.RootElement;
                        sql = root.GetProperty("sql").GetString() ?? string.Empty;
                    }
                    catch
                    {
                        // malformed args
                    }

                    // Safety checks: only allow SELECT statements, forbid ';' chaining, forbid keywords that mutate data.
                    if (string.IsNullOrWhiteSpace(sql) || !IsSafeSelect(sql))
                    {
                        var err = JsonSerializer.Serialize(new { error = "Forbidden or invalid SQL. Only single SELECT statements allowed." });
                        messages.Add(
                            new ToolChatMessage(
                                call.Id,
                                [ChatMessageContentPart.CreateTextPart(err)]
                            )
                        );
                        break;
                    }

                    // Run the SQL using injected executor
                    try
                    {
                        var resultJson = await _sqlExecutor.ExecuteQueryAsync(sql, ct);
                        // Executor should return a compact JSON object like { rows: [ {col:value, ...}, ... ] }
                        messages.Add(
                            new ToolChatMessage(
                                call.Id,
                                [ChatMessageContentPart.CreateTextPart(resultJson)]
                            )
                        );
                    }
                    catch (Exception ex)
                    {
                        var err = JsonSerializer.Serialize(new { error = ex.Message });
                        messages.Add(
                            new ToolChatMessage(
                                call.Id,
                                [ChatMessageContentPart.CreateTextPart(err)]
                            )
                        );
                    }

                    break;
                }

            default:
                messages.Add(
                    new ToolChatMessage(
                        call.Id,
                        [
                            ChatMessageContentPart.CreateTextPart(
                                    $"Unknown tool: {call.FunctionName}"
                                ),
                        ]
                    )
                );
                break;
        }
    }

    private static bool IsSafeSelect(string sql)
    {
        if (string.IsNullOrWhiteSpace(sql)) return false;
        var trimmed = sql.Trim();
        // Quick guard: must start with SELECT (case-insensitive)
        if (!trimmed.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase)) return false;

        // Disallow semicolons (prevent multiple statements)
        if (trimmed.Contains(";")) return false;

        // Disallow destructive keywords
        var forbidden = new[] { "INSERT", "UPDATE", "DELETE", "DROP", "ALTER", "TRUNCATE", "MERGE", "EXEC", "CREATE" };
        foreach (var k in forbidden)
            if (trimmed.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return false;

        // Optionally: restrict which tables can be queried
        // Very simple check: allow only PolkVehicleYMME and fully qualified variations
        var allowedTableNames = new[] { "PolkVehicleYMME", "dbo.PolkVehicleYMME", "Innova_20250924.dbo.PolkVehicleYMME" };
        // If any allowed table name is present, accept; otherwise reject
        if (!allowedTableNames.Any(a => trimmed.IndexOf(a, StringComparison.OrdinalIgnoreCase) >= 0))
            return false;

        return true;
    }
}

// Simple interface expected to be implemented by your app DI to actually run SQL safely.
public interface ISqlExecutor
{
    /// <summary>
    /// Execute a read-only SELECT SQL and return compact JSON like { rows: [ {col:value}, ... ] }
    /// </summary>
    Task<string> ExecuteQueryAsync(string sql, CancellationToken ct = default);
}

public class SqlExecutor : ISqlExecutor
{
    private readonly string _connectionString;
    private readonly ILogger<SqlExecutor> _logger;


    public SqlExecutor(IConfiguration config, ILogger<SqlExecutor> logger)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Missing connection string: DefaultConnection");
        _logger = logger;
    }


    public async Task<string> ExecuteQueryAsync(string sql, CancellationToken ct = default)
    {
        try
        {
            // Log sanitized SQL (avoid sensitive parameters)
            _logger.LogInformation("Executing SQL query: {Sql}", sql);


            await using var conn = new SqlConnection(_connectionString);
            var result = await conn.QueryAsync(sql);


            var options = new JsonSerializerOptions
            {
                WriteIndented = false,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };


            return JsonSerializer.Serialize(result, options);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SQL execution failed");
            return JsonSerializer.Serialize(new
            {
                Error = ex.Message
            });
        }
    }
}
