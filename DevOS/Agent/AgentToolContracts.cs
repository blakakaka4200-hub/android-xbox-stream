// DevOS adaptation of the ITool / ToolResult contract pattern from AgileAI.
// Upstream: https://github.com/kklldog/AgileAI
// AgileAI is MIT-licensed; see licenses/AgileAI-MIT.txt.
// This file is adapted for the Xbox UWP-compatible C# language/runtime surface.

using System.Threading;
using System.Threading.Tasks;

namespace DevOS.Agent
{
    public sealed class AgentToolResult
    {
        public string ToolCallId { get; set; }
        public string Content { get; set; }
        public bool IsSuccess { get; set; }
        public bool AwaitingApproval { get; set; }

        public AgentToolResult()
        {
            ToolCallId = string.Empty;
            Content = string.Empty;
            IsSuccess = true;
            AwaitingApproval = false;
        }
    }

    public sealed class AgentToolRequest
    {
        public string ToolCallId { get; set; }
        public string ToolName { get; set; }
        public string ArgumentsJson { get; set; }

        public AgentToolRequest()
        {
            ToolCallId = string.Empty;
            ToolName = string.Empty;
            ArgumentsJson = "{}";
        }
    }

    public interface IAgentTool
    {
        string Name { get; }
        string Description { get; }
        bool RequiresApproval { get; }
        Task<AgentToolResult> ExecuteAsync(AgentToolRequest request, CancellationToken cancellationToken);
    }

    public interface IToolApprovalGate
    {
        Task<bool> RequestApprovalAsync(AgentToolRequest request, CancellationToken cancellationToken);
    }
}
