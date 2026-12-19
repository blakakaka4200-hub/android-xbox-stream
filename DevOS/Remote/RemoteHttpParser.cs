using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace DevOS.Remote
{
    public enum HttpParseStatus { Complete, NeedMoreData, Rejected }

    public sealed class RemoteHttpRequest
    {
        public string Method { get; internal set; }
        public string Path { get; internal set; }
        public string Version { get; internal set; }
        public IDictionary<string, string> Headers { get; internal set; }
        public byte[] Body { get; internal set; }
    }

    /// <summary>
    /// Bounded HTTP/1.1 parser. The socket adapter must read no more than
    /// MaxRequestBytes and close the connection after one request.
    /// </summary>
    public static class RemoteHttpParser
    {
        public const int MaxHeaderBytes = 8192;
        public const int MaxBodyBytes = 65536;
        public const int MaxRequestBytes = MaxHeaderBytes + MaxBodyBytes;
        private static readonly byte[] Terminator = new byte[] { 13, 10, 13, 10 };

        public static HttpParseStatus TryParse(byte[] data, int count, out RemoteHttpRequest request)
        {
            request = null;
            if (data == null || count < 0 || count > data.Length || count > MaxRequestBytes)
                return HttpParseStatus.Rejected;

            int headerEnd = FindHeaderEnd(data, count);
            if (headerEnd < 0)
                return count > MaxHeaderBytes ? HttpParseStatus.Rejected : HttpParseStatus.NeedMoreData;
            if (headerEnd > MaxHeaderBytes) return HttpParseStatus.Rejected;

            string headerText = Encoding.ASCII.GetString(data, 0, headerEnd);
            string[] lines = headerText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length < 2) return HttpParseStatus.Rejected;

            string[] requestLine = lines[0].Split(' ');
            if (requestLine.Length != 3 ||
                (requestLine[2] != "HTTP/1.1" && requestLine[2] != "HTTP/1.0") ||
                !IsToken(requestLine[0]) || !IsSafePath(requestLine[1]))
                return HttpParseStatus.Rejected;

            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i];
                if (line.Length == 0) continue;
                int colon = line.IndexOf(':');
                if (colon <= 0) return HttpParseStatus.Rejected;
                string name = line.Substring(0, colon).Trim();
                string value = line.Substring(colon + 1).Trim();
                if (!IsToken(name) || value.IndexOf('\r') >= 0 ||
                    value.IndexOf('\n') >= 0 || headers.ContainsKey(name))
                    return HttpParseStatus.Rejected;
                headers.Add(name, value);
            }

            // Chunked transfer and ambiguous framing are deliberately unsupported.
            if (headers.ContainsKey("Transfer-Encoding") ||
                (headers.ContainsKey("Content-Length") && headers["Content-Length"].Contains(",")))
                return HttpParseStatus.Rejected;

            int bodyLength = 0;
            if (headers.ContainsKey("Content-Length") &&
                (!Int32.TryParse(headers["Content-Length"], NumberStyles.None,
                    CultureInfo.InvariantCulture, out bodyLength) ||
                 bodyLength < 0 || bodyLength > MaxBodyBytes))
                return HttpParseStatus.Rejected;

            int bodyStart = headerEnd + Terminator.Length;
            int available = count - bodyStart;
            if (available < bodyLength) return HttpParseStatus.NeedMoreData;
            if (available != bodyLength) return HttpParseStatus.Rejected;

            byte[] body = new byte[bodyLength];
            if (bodyLength > 0) Buffer.BlockCopy(data, bodyStart, body, 0, bodyLength);
            request = new RemoteHttpRequest
            {
                Method = requestLine[0].ToUpperInvariant(),
                Path = requestLine[1],
                Version = requestLine[2],
                Headers = headers,
                Body = body
            };
            return HttpParseStatus.Complete;
        }

        private static int FindHeaderEnd(byte[] data, int count)
        {
            for (int i = 0; i <= count - Terminator.Length; i++)
            {
                bool found = true;
                for (int j = 0; j < Terminator.Length; j++)
                    if (data[i + j] != Terminator[j]) { found = false; break; }
                if (found) return i;
            }
            return -1;
        }

        private static bool IsSafePath(string path)
        {
            return !String.IsNullOrEmpty(path) && path[0] == '/' &&
                   path.IndexOf('?') < 0 && path.IndexOf('#') < 0 &&
                   path.IndexOf('\\') < 0 &&
                   path.IndexOf("..", StringComparison.Ordinal) < 0 &&
                   path.IndexOf('%') < 0 && path.IndexOf(' ') < 0;
        }

        private static bool IsToken(string value)
        {
            if (String.IsNullOrEmpty(value)) return false;
            const string allowed = "!#$%&'*+-.^_|~";
            for (int i = 0; i < value.Length; i++)
            {
                char c = value[i];
                if (!(c >= '0' && c <= '9') && !(c >= 'A' && c <= 'Z') &&
                    !(c >= 'a' && c <= 'z') && allowed.IndexOf(c) < 0)
                    return false;
            }
            return true;
        }
    }
}
