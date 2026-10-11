using System.Text.Json;
using Application.Interfaces.Services;

namespace Infrastructure.Services.Providers;

/// <summary>
/// V-035: định dạng tool-calling kiểu OpenAI dùng chung cho Groq + MiniMax.
/// </summary>
internal static class OpenAiToolWire
{
    /// <summary>Message "tool" hoặc "assistant có tool_calls" ⇒ object đúng wire format; còn lại null.</summary>
    public static object? ToolMessage(ChatMessage msg)
    {
        if (msg.Role == "tool" && !string.IsNullOrEmpty(msg.ToolCallId))
            return new { role = "tool", tool_call_id = msg.ToolCallId, name = msg.ToolName ?? "", content = msg.Content };

        if (msg.Role == "assistant" && msg.ToolCalls is { Count: > 0 } calls)
            return new
            {
                role = "assistant",
                content = msg.Content,
                tool_calls = calls.Select(c => new
                {
                    id = c.Id,
                    type = "function",
                    function = new { name = c.Name, arguments = c.ArgumentsJson }
                }).ToArray()
            };

        return null;
    }

    public static object[] Tools(IReadOnlyList<ToolDefinition> tools) =>
        tools.Select(t => (object)new
        {
            type = "function",
            function = new { name = t.Name, description = t.Description, parameters = t.Parameters }
        }).ToArray();

    public static IReadOnlyList<ToolCall> ParseToolCalls(JsonElement[]? calls)
    {
        if (calls == null || calls.Length == 0) return Array.Empty<ToolCall>();
        return calls.Select(c => new ToolCall(
            Id: c.GetProperty("id").GetString() ?? "",
            Name: c.GetProperty("function").GetProperty("name").GetString() ?? "",
            ArgumentsJson: c.GetProperty("function").GetProperty("arguments").GetString() ?? "{}"
        )).ToList();
    }
}
