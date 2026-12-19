# DevOS Remote Control (LAN) — Design

## Scope

Remote Control is available only while the DevOS UWP app is running in the foreground on Xbox. It controls DevOS features, not the Xbox system dashboard, arbitrary processes, or OS settings. Closing/suspending DevOS stops accepting commands and invalidates the active session.

## Topology

- Xbox UWP host: owns the UI, app lifecycle, storage permissions, and a foreground `StreamSocketListener`.
- Android phone: opens a small browser UI served by DevOS on the local network.
- Transport: HTTP/1.1 over the local network for the first prototype. Do not expose the listener through router port forwarding. Bind only to interfaces appropriate for the local LAN where supported.
- Pairing: Xbox displays a short-lived, one-time pairing code. Phone submits it once; Xbox issues a cryptographically random session token with a short expiry. Store only a verifier/hash where practical. The token is sent in an Authorization header, never in URLs or logs.
- Session: revoke on app exit/suspend, explicit disconnect, pairing reset, or expiry. Pairing code is single-use and rate-limited.

## Initial API (v1)

All routes except `GET /api/v1/health` require a valid bearer token.

| Method | Route | Purpose |
|---|---|---|
| GET | /api/v1/health | App availability/version; no private data |
| POST | /api/v1/pair | Exchange one-time code for session token |
| POST | /api/v1/session/revoke | Revoke current session |
| GET | /api/v1/state | Current DevOS page and safe capability flags |
| POST | /api/v1/navigation | Navigate within DevOS allowlisted pages |
| GET | /api/v1/files | List only the currently user-approved root |
| POST | /api/v1/transfers | Start an explicitly selected upload/download |
| GET | /api/v1/transfers/{id} | Transfer progress |
| POST | /api/v1/transfers/{id}/cancel | Cancel transfer |
| POST | /api/v1/agent/messages | Submit a prompt to the DevOS agent |
| GET | /api/v1/logs | Read bounded, redacted application logs |

No generic shell, arbitrary URL fetch, arbitrary file path, process launch, Xbox system input injection, or unrestricted tool-execution endpoint is permitted.

## Security requirements

1. Pairing code: generated from a cryptographically secure RNG, displayed on Xbox, expires quickly, one successful use, bounded attempts and cooldown.
2. Session token: at least 256 bits of random entropy; short expiry; revocable; constant-time verifier comparison where applicable.
3. Network: no wildcard CORS. Prefer same-origin browser UI. Reject unexpected Host/Origin values; never trust Origin as authentication.
4. Limits: request body cap, header cap, connection/concurrency cap, idle/read timeout, and per-route rate limits.
5. Validation: strict JSON schema/allowlists; canonicalize storage selections through granted StorageFolder/StorageFile handles, never accept raw absolute paths.
6. Dangerous operations: delete, overwrite, move, rename, and agent tools with side effects require explicit confirmation on the Xbox screen.
7. Privacy: redact bearer tokens, pairing codes, prompts/secrets, and sensitive file names from logs. Keep bounded logs.
8. Lifecycle: stop listener and revoke sessions when app is no longer active; do not claim a background daemon.
9. TLS: local HTTP is only a prototype on a trusted private LAN. Before release, evaluate a certificate/pinning strategy that is usable from Android browsers. Never describe token-only HTTP as end-to-end encrypted.

## Implementation stages

- R1: contracts, threat model, route allowlist, pairing/session state machine.
- R2: UWP StreamSocketListener transport and bounded HTTP parser; health/state endpoints.
- R3: Android-friendly same-origin remote UI and navigation.
- R4: file browsing and transfer using Storage APIs and user-granted folders.
- R5: agent prompts and approval queue.
- R6: device testing on Xbox and Android; test lifecycle, malformed requests, replay, brute-force, concurrency, and disconnects.

## Known platform boundary

The UWP app controls its own UI and features. Remote Control does not turn DevOS into a general Xbox remote, does not control the Xbox system dashboard, and cannot bypass UWP sandbox permissions. Implementation must be validated on the actual Xbox package; repository contracts/specification alone are not a working deployed server.


## R1 implementation status

The repository now includes a transport-independent in-memory session manager:
- one-time 8-digit pairing code, 2-minute lifetime;
- five failed attempts trigger a one-minute lockout;
- successful pairing consumes the code and creates a 256-bit random bearer token;
- only a SHA-256 token verifier is retained in memory;
- session lifetime is 15 minutes; explicit revoke and process disposal clear the verifier;
- bearer tokens are compared using a fixed-time byte loop.

A route policy helper defines the initial method/path allowlist and identifies which routes require a session. The HTTP host must call these helpers before dispatching any request.

These classes are not yet wired to a StreamSocketListener. The current repository snapshot does not contain a complete UWP app project/manifest or existing listener host, so the next integration step must first establish that host rather than pretending these contracts are a runnable Xbox build. The pairing code must be shown only on the Xbox screen and must never be written to logs.


## R1/R2 portable core progress

Added `RemoteHttpParser` to the transport-independent core:
- header limit 8 KiB and body limit 64 KiB;
- Content-Length is interpreted as bytes;
- duplicate headers, duplicate/ambiguous Content-Length, Transfer-Encoding/chunked, unsafe paths, oversized bodies, and extra trailing bytes are rejected;
- partial headers/bodies return NeedMoreData so a future socket adapter can continue reading;
- parser deliberately handles one request per connection; the future host must enforce a read timeout and close after response.

A no-dependency .NET test harness now covers pairing/session lifecycle, rate limiting, route allowlisting, path traversal rejection, HTTP byte framing, duplicate Content-Length, chunked rejection, and partial-body handling. GitHub Actions workflow `.github/workflows/remote-control.yml` builds the portable core and runs these tests.

The Actions runs have been created but are still queued/in progress at the time of this update; do not treat the tests as passed until a completed green run is visible. The actual UWP StreamSocketListener adapter and Android-served remote page are still pending. No complete UWP host project is currently present in this branch.
