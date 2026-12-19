using System;
using System.Collections.Generic;

namespace DevOS.Remote
{
    public static class RemoteRequestPolicy
    {
        private static readonly HashSet<string> ReadOnlyRoutes =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "GET /api/v1/health",
                "GET /api/v1/state",
                "GET /api/v1/files",
                "GET /api/v1/logs"
            };

        private static readonly HashSet<string> MutatingRoutes =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "POST /api/v1/session/revoke",
                "POST /api/v1/navigation",
                "POST /api/v1/transfers",
                "POST /api/v1/agent/messages"
            };

        public static bool IsKnownRoute(string method, string path)
        {
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(path))
                return false;

            string key = method.ToUpperInvariant() + " " + path;
            return ReadOnlyRoutes.Contains(key) || MutatingRoutes.Contains(key) ||
                   key == "POST /api/v1/pair";
        }

        public static bool RequiresSession(string method, string path)
        {
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(path))
                return true;

            string key = method.ToUpperInvariant() + " " + path;
            return key != "GET /api/v1/health" && key != "POST /api/v1/pair";
        }

        public static RemoteOperationRisk GetRisk(string method, string path)
        {
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(path))
                return RemoteOperationRisk.Destructive;

            string key = method.ToUpperInvariant() + " " + path;
            if (ReadOnlyRoutes.Contains(key))
                return RemoteOperationRisk.ReadOnly;
            if (MutatingRoutes.Contains(key) || key == "POST /api/v1/pair")
                return RemoteOperationRisk.Mutating;

            // Unknown routes are denied by IsKnownRoute and treated as highest risk.
            return RemoteOperationRisk.Destructive;
        }
    }
}
