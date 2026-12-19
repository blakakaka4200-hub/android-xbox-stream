using System;
using System.Collections.Generic;

namespace DevOS.Remote
{
    // Transport-neutral v1 contracts. The UWP host remains responsible for
    // authentication, JSON parsing, request limits, and lifecycle enforcement.
    public static class RemoteApiV1
    {
        public const string Health = "/api/v1/health";
        public const string Pair = "/api/v1/pair";
        public const string RevokeSession = "/api/v1/session/revoke";
        public const string State = "/api/v1/state";
        public const string Navigation = "/api/v1/navigation";
        public const string Files = "/api/v1/files";
        public const string Transfers = "/api/v1/transfers";
        public const string AgentMessages = "/api/v1/agent/messages";
        public const string Logs = "/api/v1/logs";
    }

    public sealed class PairRequest
    {
        public string Code { get; set; }
    }

    public sealed class PairResponse
    {
        public string AccessToken { get; set; }
        public DateTimeOffset ExpiresAtUtc { get; set; }
    }

    public sealed class NavigationRequest
    {
        // Must be checked against a fixed in-app route allowlist.
        public string PageId { get; set; }
    }

    public sealed class AgentMessageRequest
    {
        public string Message { get; set; }
        public string ConversationId { get; set; }
    }

    public sealed class RemoteStateResponse
    {
        public string CurrentPageId { get; set; }
        public string AppVersion { get; set; }
        public IList<string> Capabilities { get; set; }
    }

    public enum RemoteOperationRisk
    {
        ReadOnly = 0,
        Mutating = 1,
        Destructive = 2
    }

    public sealed class RemoteApprovalRequest
    {
        public string OperationId { get; set; }
        public string Summary { get; set; }
        public RemoteOperationRisk Risk { get; set; }
    }
}
