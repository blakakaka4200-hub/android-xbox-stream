// Approval-gated tool execution, adapted to DevOS's restricted Xbox tool allowlist.
// The approval-gate pattern is informed by AgileAI (MIT): https://github.com/kklldog/AgileAI

using System;
using System.Threading;
using System.Threading.Tasks;

namespace DevOS.Agent
{
    public sealed class ToolExecutor
    {
        private readonly ToolRegistry _registry;
        private readonly IToolApprovalGate _approvalGate;

        public ToolExecutor(ToolRegistry registry, IToolApprovalGate approvalGate)
        {
            _registry = registry ?? throw new ArgumentNullException(nameof(registry));
            _approvalGate = approvalGate;
        }

        public async Task<AgentToolResult> ExecuteAsync(
            AgentToolRequest request, CancellationToken cancellationToken)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            IAgentTool tool;
            if (!_registry.TryGetTool(request.ToolName, out tool))
            {
                return Failure(request, "Tool is not registered or is not allowed.");
            }

            if (tool.RequiresApproval)
            {
                if (_approvalGate == null)
                    return Failure(request, "This operation requires user approval.");

                bool approved = await _approvalGate.RequestApprovalAsync(request, cancellationToken);
                if (!approved)
                    return Failure(request, "Operation was not approved.");
            }

            try
            {
                AgentToolResult result = await tool.ExecuteAsync(request, cancellationToken);
                if (result == null)
                    return Failure(request, "Tool returned no result.");
                result.ToolCallId = request.ToolCallId;
                return result;
            }
            catch (OperationCanceledException)
            {
                return Failure(request, "Operation cancelled.");
            }
            catch (Exception)
            {
                // Do not leak local paths, API keys, or exception details into the model transcript.
                return Failure(request, "Tool execution failed. See the local diagnostic log.");
            }
        }

        private static AgentToolResult Failure(AgentToolRequest request, string message)
        {
            return new AgentToolResult
            {
                ToolCallId = request.ToolCallId,
                Content = message,
                IsSuccess = false
            };
        }
    }
}
