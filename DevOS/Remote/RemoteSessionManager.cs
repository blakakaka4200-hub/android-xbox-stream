using System;
using System.Security.Cryptography;
using System.Text;

namespace DevOS.Remote
{
    /// <summary>
    /// In-memory pairing/session authority for the foreground DevOS process.
    /// Create one instance per app lifetime; Dispose it when the app stops.
    /// </summary>
    public sealed class RemoteSessionManager : IDisposable
    {
        private readonly object gate = new object();
        private readonly TimeSpan pairingLifetime = TimeSpan.FromMinutes(2);
        private readonly TimeSpan sessionLifetime = TimeSpan.FromMinutes(15);
        private readonly TimeSpan lockoutDuration = TimeSpan.FromMinutes(1);
        private const int MaxPairAttempts = 5;

        private byte[] pairingCodeHash;
        private DateTimeOffset pairingExpiresAtUtc;
        private byte[] sessionTokenHash;
        private DateTimeOffset sessionExpiresAtUtc;
        private int failedPairAttempts;
        private DateTimeOffset lockedUntilUtc;
        private bool disposed;

        public sealed class PairingCode
        {
            public string Code { get; internal set; }
            public DateTimeOffset ExpiresAtUtc { get; internal set; }
        }

        public sealed class Session
        {
            public string AccessToken { get; internal set; }
            public DateTimeOffset ExpiresAtUtc { get; internal set; }
        }

        public PairingCode CreatePairingCode()
        {
            lock (gate)
            {
                ThrowIfDisposed();
                ClearSession();
                ClearPairingCode();

                byte[] random = new byte[4];
                using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                    rng.GetBytes(random);

                // Eight digits are easy to enter; rate limiting and short expiry
                // protect this one-time code against online guessing.
                uint value = BitConverter.ToUInt32(random, 0) % 100000000U;
                string code = value.ToString("D8");
                pairingCodeHash = Hash(Encoding.UTF8.GetBytes(code));
                pairingExpiresAtUtc = DateTimeOffset.UtcNow.Add(pairingLifetime);
                failedPairAttempts = 0;
                lockedUntilUtc = DateTimeOffset.MinValue;

                return new PairingCode { Code = code, ExpiresAtUtc = pairingExpiresAtUtc };
            }
        }

        public Session TryPair(string suppliedCode)
        {
            if (String.IsNullOrEmpty(suppliedCode) || suppliedCode.Length != 8)
                return null;

            lock (gate)
            {
                ThrowIfDisposed();
                DateTimeOffset now = DateTimeOffset.UtcNow;

                if (now < lockedUntilUtc || pairingCodeHash == null ||
                    now >= pairingExpiresAtUtc)
                    return null;

                byte[] suppliedHash = Hash(Encoding.UTF8.GetBytes(suppliedCode));
                bool matches = FixedTimeEquals(pairingCodeHash, suppliedHash);
                Array.Clear(suppliedHash, 0, suppliedHash.Length);

                if (!matches)
                {
                    failedPairAttempts++;
                    if (failedPairAttempts >= MaxPairAttempts)
                    {
                        lockedUntilUtc = now.Add(lockoutDuration);
                        ClearPairingCode();
                    }
                    return null;
                }

                ClearPairingCode();
                failedPairAttempts = 0;

                byte[] tokenBytes = new byte[32];
                using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
                    rng.GetBytes(tokenBytes);

                string token = Base64UrlEncode(tokenBytes);
                sessionTokenHash = Hash(tokenBytes);
                Array.Clear(tokenBytes, 0, tokenBytes.Length);
                sessionExpiresAtUtc = now.Add(sessionLifetime);

                return new Session { AccessToken = token, ExpiresAtUtc = sessionExpiresAtUtc };
            }
        }

        public bool IsSessionValid(string bearerToken)
        {
            if (String.IsNullOrEmpty(bearerToken) || bearerToken.Length > 128)
                return false;

            lock (gate)
            {
                if (disposed || sessionTokenHash == null)
                    return false;

                if (DateTimeOffset.UtcNow >= sessionExpiresAtUtc)
                {
                    ClearSession();
                    return false;
                }

                byte[] tokenBytes;
                try { tokenBytes = Base64UrlDecode(bearerToken); }
                catch (FormatException) { return false; }

                byte[] candidateHash = Hash(tokenBytes);
                Array.Clear(tokenBytes, 0, tokenBytes.Length);
                bool valid = FixedTimeEquals(sessionTokenHash, candidateHash);
                Array.Clear(candidateHash, 0, candidateHash.Length);
                return valid;
            }
        }

        public void RevokeSession()
        {
            lock (gate)
            {
                ThrowIfDisposed();
                ClearSession();
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                ClearSession();
                ClearPairingCode();
                disposed = true;
            }
        }

        private void ClearPairingCode()
        {
            if (pairingCodeHash != null)
                Array.Clear(pairingCodeHash, 0, pairingCodeHash.Length);
            pairingCodeHash = null;
            pairingExpiresAtUtc = DateTimeOffset.MinValue;
        }

        private void ClearSession()
        {
            if (sessionTokenHash != null)
                Array.Clear(sessionTokenHash, 0, sessionTokenHash.Length);
            sessionTokenHash = null;
            sessionExpiresAtUtc = DateTimeOffset.MinValue;
        }

        private void ThrowIfDisposed()
        {
            if (disposed) throw new ObjectDisposedException("RemoteSessionManager");
        }

        private static byte[] Hash(byte[] value)
        {
            using (SHA256 sha = SHA256.Create())
                return sha.ComputeHash(value);
        }

        private static bool FixedTimeEquals(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length)
                return false;

            int difference = 0;
            for (int i = 0; i < left.Length; i++)
                difference |= left[i] ^ right[i];
            return difference == 0;
        }

        private static string Base64UrlEncode(byte[] value)
        {
            return Convert.ToBase64String(value).TrimEnd('=')
                .Replace('+', '-').Replace('/', '_');
        }

        private static byte[] Base64UrlDecode(string value)
        {
            string normalized = value.Replace('-', '+').Replace('_', '/');
            switch (normalized.Length % 4)
            {
                case 0: break;
                case 2: normalized += "=="; break;
                case 3: normalized += "="; break;
                default: throw new FormatException("Invalid base64url token.");
            }
            return Convert.FromBase64String(normalized);
        }
    }
}
