# DevOS — GitHub research and implementation plan

Research date: 2026-12-19

This document records reusable ideas found in public repositories. It is an engineering assessment, not a claim that third-party code has been copied or tested in DevOS.

## Repositories reviewed

### 1. X-Files — Xbox-first UWP file manager
- Repository: https://github.com/marcelofrau/x-files-uwp
- License: GPL-3.0.
- Useful ideas: gamepad-first three-column/Miller navigation, file preview, context actions, favorites, logs, archive browsing, media playback, text editor.
- Technical notes: its README describes native directory scanning/P/Invoke and Xbox-specific controller input.
- DevOS decision: use the interaction model and feature list as inspiration; do not copy source code into DevOS unless we deliberately adopt GPL-3.0 obligations and verify every dependency. Prefer UWP Storage APIs and an explicit file/folder access model first.

### 2. UWP Spider Launcher — Xbox Developer Mode launcher
- Repository: https://github.com/BBCPrince/UWP-Spider-Launcher
- Stack: C#/XAML, UWP .NET Native, native helpers.
- Useful ideas: controller-friendly layout, USB/Wi-Fi import flows, resumable transfer, progress reporting, file hash/version verification, storage management, dependency and third-party notices.
- Constraints: experimental project with game-specific preparation/runtime requirements; it is not a general-purpose DevOS shell. The repository documents Xbox UWP memory constraints and explicitly separates external runtime inputs.
- DevOS decision: borrow the architecture patterns for a future LAN transfer/import screen and integrity checks, not its game-specific runtime or preparation pipeline. Review each component license in its licenses/ and THIRD-PARTY-NOTICES files before any code reuse.

### 3. AgileAI — modular .NET agent framework
- Repository: https://github.com/kklldog/AgileAI
- License: MIT.
- Useful ideas: provider abstraction, tool/function calling, multi-turn sessions, approval-aware tool execution, session persistence, local skills and tests.
- Compatibility: the project is a modern .NET SDK and should not be assumed to run inside the current UWP .NET Native application.
- DevOS decision: reproduce the small, compatible architectural patterns in a UWP-friendly core. Do not add the full framework/package until its target frameworks and transitive dependencies are proven compatible.

### 4. NETStandard.HttpListener — UWP HTTP server reference
- Repository: https://github.com/StefH/NETStandard.HttpListener
- Useful idea: a shared HTTP abstraction backed by StreamSocketListener on UWP.
- Warning: its README calls it an early concept and notes incomplete HTTP parsing/authentication/content-type handling.
- DevOS decision: keep our own small, explicit HTTP/1.1 subset for the limited LAN API, with strict request limits and tests; do not blindly import this library.

### 5. Microsoft StreamSocket sample
- Sample: https://learn.microsoft.com/en-us/samples/microsoft/windows-universal-samples/streamsocket/
- Useful ideas: canonical UWP StreamSocketListener lifecycle, socket receive/send, manifest network capabilities and UWP network-isolation notes.
- DevOS decision: use it as the platform reference for server lifecycle and socket handling.

## Recommended DevOS implementation order

### P0 — security and reliability
1. Replace the ad-hoc HTTP parsing with a bounded parser: validate request line, headers, method, path, content length and UTF-8 body; reject malformed and oversized requests.
2. Add explicit OPTIONS handling only if browser clients are supported; restrict CORS origins instead of returning wildcard access.
3. Require the random token for every non-health endpoint; avoid writing the token to logs. Add token rotation and a stop/restart lifecycle test.
4. Add connection/request timeouts, a maximum request body, concurrency limits and structured error responses.
5. Never echo raw OpenAI error bodies to the UI; sanitize errors and add cancellation/timeout handling.

### P1 — agent architecture
1. Introduce small interfaces: IAgentProvider, ILocalTool, IConversationStore.
2. Keep deterministic local commands separate from AI orchestration.
3. Add a tool registry with strict argument schemas and an allowlist. The model may request a tool; the app validates and executes it. No shell, arbitrary process launch, or unrestricted filesystem access.
4. Require user confirmation for destructive or network-visible actions.
5. Persist conversation sessions in ApplicationData.Current.LocalFolder with bounded retention.

### P2 — Xbox dashboard and file manager
1. Gamepad-first navigation with visible A/B/Start/Back hints and focus-safe controls.
2. File browser using StorageFolder/StorageFile and StorageApplicationPermissions.FutureAccessList for user-granted locations.
3. Three-column browser and metadata preview; then copy/move/rename/delete with confirmation.
4. Add favorites, recent items, operation progress, and a rotating local log viewer.
5. Add ZIP support only after selecting a UWP-compatible library and checking its license, size, and .NET Native compatibility.

### P3 — LAN transfer
1. Pair phone/browser to Xbox using a one-time pairing code and short-lived session token.
2. Upload/download only to an app-owned or explicitly user-selected folder.
3. Add resumable transfer, SHA-256 verification, progress and cancellation.
4. Bind only on the intended private network; document that the server runs only while the app is in the foreground.

## Current code review notes

The inspected MVP already uses PasswordVault for the API key, a random per-run LAN token, and a LocalFolder-only file listing. The current LocalApiServer still needs hardened HTTP framing and limits: it reads Content-Length into a character buffer (HTTP Content-Length is bytes), has no OPTIONS/preflight path, returns wildcard CORS, and does not enforce a connection timeout or concurrency cap. The AI client also returns the full upstream error body and creates a new HttpClient per request. These are concrete P0 fixes.

## Compatibility and scope guardrails

- DevOS remains a UWP app, not a replacement Xbox system shell.
- UWP sandbox and user-granted storage boundaries remain in force.
- No arbitrary EXE/shell execution or system-wide file access.
- The LAN API is foreground-only; do not advertise it as a persistent background daemon.
- Every dependency must be checked for UWP/.NET Native support, license, size, and transitive dependencies.
- Build success and Xbox runtime behavior must be verified separately; a successful desktop compile alone is not proof of Xbox compatibility.
