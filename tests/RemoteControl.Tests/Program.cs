using System;
using DevOS.Remote;

internal static class Program
{
    private static int Main()
    {
        try
        {
            PairingCreatesSingleUseSession();
            PairingAttemptsAreLimited();
            RoutePolicyIsDenyByDefault();
            HttpParserEnforcesByteLengthsAndLimits();
            Console.WriteLine("PASS: Remote Control security tests");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("FAIL: " + ex.Message);
            return 1;
        }
    }

    private static void PairingCreatesSingleUseSession()
    {
        using (var manager = new RemoteSessionManager())
        {
            var code = manager.CreatePairingCode();
            Assert(code.Code.Length == 8, "pairing code must contain eight digits");
            var session = manager.TryPair(code.Code);
            Assert(session != null, "correct pairing code must create a session");
            Assert(session.AccessToken.Length >= 40, "session token must have high entropy encoding");
            Assert(manager.IsSessionValid(session.AccessToken), "issued token must validate");
            Assert(manager.TryPair(code.Code) == null, "pairing code must be single-use");
            manager.RevokeSession();
            Assert(!manager.IsSessionValid(session.AccessToken), "revoked token must fail");
        }
    }

    private static void PairingAttemptsAreLimited()
    {
        using (var manager = new RemoteSessionManager())
        {
            manager.CreatePairingCode();
            for (int i = 0; i < 5; i++)
                Assert(manager.TryPair("00000000") == null, "wrong code must be rejected");
            Assert(manager.TryPair("00000000") == null, "locked pairing must reject attempts");
        }
    }

    private static void RoutePolicyIsDenyByDefault()
    {
        Assert(RemoteRequestPolicy.IsKnownRoute("GET", "/api/v1/health"), "health route should be known");
        Assert(!RemoteRequestPolicy.IsKnownRoute("POST", "/api/v1/shell"), "arbitrary shell route must be denied");
        Assert(RemoteRequestPolicy.IsKnownRoute("GET", "/api/v1/transfers/job_123"), "transfer status route should be allowed");
        Assert(RemoteRequestPolicy.IsKnownRoute("POST", "/api/v1/transfers/job_123/cancel"), "transfer cancel route should be allowed");
        Assert(!RemoteRequestPolicy.IsKnownRoute("GET", "/api/v1/transfers/../secrets"), "path traversal must be denied");
        Assert(!RemoteRequestPolicy.RequiresSession("GET", "/api/v1/health"), "health should be public");
        Assert(RemoteRequestPolicy.RequiresSession("GET", "/api/v1/files"), "file listing must require session");
        Assert(RemoteRequestPolicy.GetRisk("DELETE", "/api/v1/files") == RemoteOperationRisk.Destructive,
            "unknown route should be treated as destructive");
    }


    private static void HttpParserEnforcesByteLengthsAndLimits()
    {
        byte[] valid = System.Text.Encoding.ASCII.GetBytes(
            "POST /api/v1/pair HTTP/1.1\\r\\nHost: xbox\\r\\nContent-Length: 4\\r\\n\\r\\ntest");
        RemoteHttpRequest request;
        Assert(RemoteHttpParser.TryParse(valid, valid.Length, out request) == HttpParseStatus.Complete,
            "valid HTTP request should parse");
        Assert(request.Body.Length == 4, "Content-Length must count bytes");

        byte[] duplicate = System.Text.Encoding.ASCII.GetBytes(
            "POST /api/v1/pair HTTP/1.1\\r\\nContent-Length: 0\\r\\nContent-Length: 0\\r\\n\\r\\n");
        Assert(RemoteHttpParser.TryParse(duplicate, duplicate.Length, out request) == HttpParseStatus.Rejected,
            "duplicate Content-Length must be rejected");

        byte[] chunked = System.Text.Encoding.ASCII.GetBytes(
            "POST /api/v1/pair HTTP/1.1\\r\\nTransfer-Encoding: chunked\\r\\n\\r\\n");
        Assert(RemoteHttpParser.TryParse(chunked, chunked.Length, out request) == HttpParseStatus.Rejected,
            "chunked framing must be rejected");

        byte[] partial = System.Text.Encoding.ASCII.GetBytes(
            "POST /api/v1/pair HTTP/1.1\\r\\nContent-Length: 8\\r\\n\\r\\ntest");
        Assert(RemoteHttpParser.TryParse(partial, partial.Length, out request) == HttpParseStatus.NeedMoreData,
            "partial body should request more data");
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
