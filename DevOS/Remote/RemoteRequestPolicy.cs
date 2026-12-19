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
            string key = MakeKey(method, path);
            if (key == null) return false;
            if (ReadOnlyRoutes.Contains(key) || MutatingRoutes.Contains(key) ||
                key == "POST /api/v1/pair")
                return true;

            string[] segments = path.Split('/');
            if (segments.Length == 5 &&
                segments[1] == "api" && segments[2] == "v1" &&
                segments[3] == "transfers" && IsSafeId(segments[4]))
            {
                return method.Equals("GET", StringComparison.OrdinalIgnoreCase) ||
                       (method.Equals("POST", StringComparison.OrdinalIgnoreCase) &&
                        false);
            }

            if (segments.Length == 6 &&
                segments[1] == "api" && segments[2] == "v1" &&
                segments[3] == "transfers" && IsSafeId(segments[4]) &&
                segments[5] == "cancel")
                return method.Equals("POST", StringComparison.OrdinalIgnoreCase);

            return false;
        }

        public static bool RequiresSession(string method, string path)
        {
            string key = MakeKey(method, path);
            return key != "GET /api/v1/health" && key != "POST /api/v1/pair";
        }

        public static RemoteOperationRisk GetRisk(string method, string path)
        {
            string key = MakeKey(method, path);
            if (key != null && ReadOnlyRoutes.Contains(key))
                return RemoteOperationRisk.ReadOnly;
            if (key != null && (MutatingRoutes.Contains(key) || key == "POST /api/v1/pair"))
                return RemoteOperationRisk.Mutating;

            if (IsKnownRoute(method, path) &&
                method.Equals("GET", StringComparison.OrdinalIgnoreCase))
                return RemoteOperationRisk.ReadOnly;

            return RemoteOperationRisk.Destructive;
        }

        private static string MakeKey(string method, string path)
        {
            if (String.IsNullOrEmpty(method) || String.IsNullOrEmpty(path) ||
                path[0] != '/' || path.IndexOf('?') >= 0 || path.IndexOf('#') >= 0)
                return null;
            return method.ToUpperInvariant() + " " + path;
        }

        private static bool IsSafeId(string value)
        {
            if (String.IsNullOrEmpty(value) || value.Length > 64)
                return false;
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') &&
                    !(c >= '0' && c <= '9') && c != '-' && c != '_')
                    return false;
            }
            return true;
        }
    }
}
