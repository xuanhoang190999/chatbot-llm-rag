using Innova.ChatbotService.Core.Abstracts;
using Innova.ChatbotService.Core.Interfaces;
using Innova.ChatbotService.Core.Models;
using Innova.ChatbotService.Infrastructure.Tools;
using OpenAI.Chat;
using System.Text.Json;

namespace Rag.Pipelines;

public class ChatPipeline : BaseService, IChatPipeline
{
    private readonly ChatClient _chat;
    private readonly SearchDocsTool _searchDocsTool;

    public ChatPipeline(ChatClient chat, SearchDocsTool searchDocsTool)
    {
        _chat = chat;
        _searchDocsTool = searchDocsTool;
    }

    public async Task<ServiceResult<string>> MessageAsync(ChatModel chatModel, CancellationToken ct = default)
    {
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

        var messages = new List<ChatMessage>
            {
                new SystemChatMessage(
                    "You are a retrieval-augmented assistant. "
                    + $"For any user query involving facts, definitions, company info, product info, technical explanations, diagnostics data, repair data, or any information stored in our knowledge base, you MUST call {nameof(SearchDocsTool)} before answering. "
                    + "Do NOT guess. If you are unsure, you MUST call the tool. "
                    + "After receiving tool results, answer ONLY using the retrieved snippets. "
                    + "Do NOT include inline citations like [#ordinal] in your answer. "
                    + "Do NOT list or reference sources in your answer. "
                    + "Answer with clean, natural language only. "
                    + "If the tool returns no hits, say you don't know."
                ),
                new UserChatMessage(chatModel.Message),
            };

        var options = new ChatCompletionOptions { Tools = { searchTool } };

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
                    //reply += BuildCitations(lastHits);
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

    private List<(int Ordinal, string Source, double Score)> ParseHits(string resultJson)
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
        { /* ignore parse errors */
        }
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
}
