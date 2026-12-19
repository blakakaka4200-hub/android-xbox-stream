// P/Invoke boundary for the optional Rust core DLL.
// The Rust side writes into caller-owned buffers; no Rust allocation crosses the ABI.

using System;
using System.Runtime.InteropServices;

namespace DevOS.Interop
{
    internal static class DevOsCore
    {
        private const string LibraryName = "devos_core.dll";

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "devos_core_abi_version")]
        private static extern uint AbiVersionNative();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "devos_sha256_hex")]
        private static extern int Sha256HexNative(byte[] input, UIntPtr inputLength, [Out] byte[] output, UIntPtr outputCapacity);

        public static bool IsCompatible
        {
            get
            {
                try { return AbiVersionNative() == 1; }
                catch (DllNotFoundException) { return false; }
                catch (EntryPointNotFoundException) { return false; }
                catch (BadImageFormatException) { return false; }
            }
        }

        public static string Sha256Hex(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (!IsCompatible) throw new InvalidOperationException("Rust core DLL is unavailable or has an incompatible ABI.");

            var output = new byte[65];
            int written = Sha256HexNative(data, new UIntPtr((uint)data.Length), output, new UIntPtr(65));
            if (written != 64) throw new InvalidOperationException("Rust core returned an invalid SHA-256 result.");
            return System.Text.Encoding.ASCII.GetString(output, 0, 64);
        }
    }
}
