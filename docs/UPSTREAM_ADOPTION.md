# Upstream code adoption

This branch adds the first DevOS integration slice.

## AgileAI — MIT

Source: https://github.com/kklldog/AgileAI

- The in-memory tool registry is adapted from `src/AgileAI.Core/InMemoryToolRegistry.cs`.
- The tool contract/result shape follows `src/AgileAI.Abstractions/ITool.cs`, `IToolRegistry.cs`, and `ToolResult.cs`.
- The approval-gated execution model is adapted to a small UWP-compatible host contract.
- The current AgileAI package targets .NET 10, so the complete package is not referenced by the Xbox UWP app. Only the small compatible pattern is carried into DevOS.
- MIT notice is retained at `licenses/AgileAI-MIT.txt`.

## UWP Spider Launcher — GPL-3.0

Source: https://github.com/BBCPrince/UWP-Spider-Launcher

Reviewed its Xbox UWP x64 project settings, controller-oriented UI, Wi-Fi receiver, resumable transfer, progress, and verification design. Its launcher source is GPL-3.0. No Spider Launcher source files are copied into DevOS in this integration slice. Reusing its implementation would require a deliberate GPL-3.0 distribution decision and corresponding source/notices obligations.

## x-files-uwp — GPL-3.0

Source: https://github.com/marcelofrau/x-files-uwp

Reviewed its file-manager feature set and navigation patterns. Its source is GPL-3.0; no source files are copied into DevOS here.

## Rust core

A new DevOS-owned Rust `cdylib` exports a small versioned C ABI and SHA-256 helper. It uses caller-owned buffers so Rust allocations and Rust string/vector layouts never cross the FFI boundary. The ABI is a proof of concept; DLL loading and performance must be validated in a packaged Xbox UWP x64 app.
