# Rust feasibility for DevOS on Xbox One S

Decision date: 2026-12-19

## Decision

Use a hybrid architecture: keep the Xbox-facing application as a packaged x64 UWP app (C# + XAML), and introduce Rust as a native x64 library for portable, CPU-oriented core logic. Do not attempt to deploy a standalone Rust executable as the DevOS app.

Microsoft documents x64 UWP packages as the Xbox architecture and describes Xbox app development using UWP with C#/XAML or native C++/WinRT. The app must remain within the UWP app model, package identity, capabilities, and API restrictions.

References:
- https://learn.microsoft.com/en-us/windows/msix/package/device-architecture
- https://learn.microsoft.com/en-us/windows/uwp/apps-for-xbox/development-options
- https://learn.microsoft.com/en-us/windows/uwp/apps-for-xbox/application-architecture
- https://learn.microsoft.com/en-us/windows/apps/get-started/windows-developer-faq

## Proposed split

### C# / XAML UWP host
- App lifecycle, navigation, focus and gamepad UI.
- Windows Runtime APIs and UWP permissions/capabilities.
- StorageFile/StorageFolder and FutureAccessList access.
- StreamSocketListener lifecycle and socket integration.
- PasswordVault and secure handling of credentials.
- Package manifest and Xbox x64 packaging.

### Rust native core (x64 MSVC)
- Bounded HTTP request parser and protocol validation.
- SHA-256, chunk verification and resumable transfer bookkeeping.
- Archive indexing/extraction after choosing a compatible audited crate.
- Local command/tool registry logic that does not directly call WinRT.
- Data validation, serialization and unit-tested algorithms.

Interop:
- Compile a Rust cdylib for x86_64-pc-windows-msvc.
- Export a small versioned C ABI (extern C) with opaque handles, explicit buffer lengths, status codes and a free_buffer function.
- Call it from C# using P/Invoke. Never pass Rust-owned strings/collections directly across the ABI.
- Keep WinRT objects, StorageFile handles, sockets and PasswordVault calls in the C# host; pass byte buffers and plain data to Rust.
- Package the native DLL with the UWP app and verify that the Xbox loader accepts it in a real x64 package. If packaging/runtime restrictions block this, retain the affected module in C#.

## What not to do
- Do not ship a standalone Rust .exe and expect Xbox UWP to launch it.
- Do not use unrestricted filesystem or shell APIs.
- Do not let the Rust core bypass UWP storage permissions.
- Do not move all UI/platform integration to Rust before a minimal interop proof works.
- Do not assume arbitrary crates compile for UWP or are compatible with the MSVC ABI, UWP API subset, or .NET Native/AOT packaging.
- Do not use Tokio or crates requiring unsupported OS facilities without a dedicated Xbox/UWP compatibility test.

## Implementation sequence
1. Add a minimal Rust cdylib exposing devos_core_version() and a safe byte-buffer round-trip.
2. Build it for x86_64-pc-windows-msvc; record compiler/toolchain versions.
3. Add the DLL to the UWP package and call it from a C# smoke-test page.
4. Build and install the x64 package on Xbox One S Developer Mode. This is the go/no-go gate.
5. If successful, move SHA-256/chunk validation and HTTP parsing into Rust, with unit tests and fuzz tests on desktop.
6. Keep UWP socket/storage/credential operations in C#.
7. Only then evaluate archive crates and a Rust agent/tool engine.

## Acceptance criteria
- UWP package architecture is x64 and package installs/launches on Xbox One S Dev Mode.
- Native Rust library loads from the package without dynamic downloads or external executables.
- P/Invoke ABI tests pass for empty, small, large and invalid buffers.
- No Rust panic crosses the FFI boundary; exported functions contain panics where possible and return error codes.
- Storage access continues to be performed through UWP-granted APIs.
- Release build and Xbox runtime test are both recorded; desktop build success alone is insufficient.

## Conclusion

Rust is viable as a carefully isolated native core, not as a drop-in replacement for the UWP application model. The first implementation milestone is a tiny x64 Rust DLL + C# P/Invoke smoke test on Xbox. No claim of Xbox compatibility should be made until that test succeeds.