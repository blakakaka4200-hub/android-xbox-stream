//! Minimal, versioned C ABI for the DevOS Xbox UWP host.
//! Build target: x86_64-pc-windows-msvc. Xbox/UWP loading still requires device validation.

use sha2::{Digest, Sha256};
use std::panic::{catch_unwind, AssertUnwindSafe};
use std::slice;

const MAX_INPUT: usize = 64 * 1024 * 1024;

#[no_mangle]
pub extern "C" fn devos_core_abi_version() -> u32 {
    1
}

/// Writes 64 lowercase ASCII hex bytes to the caller-owned output buffer.
/// Returns 64 on success, -1 for invalid pointers/capacity, -2 for oversized input,
/// and -3 if an internal panic is caught. No Rust-owned memory crosses the ABI.
#[no_mangle]
pub unsafe extern "C" fn devos_sha256_hex(
    input: *const u8,
    input_len: usize,
    output: *mut u8,
    output_capacity: usize,
) -> i32 {
    if input.is_null() || output.is_null() || output_capacity < 64 {
        return -1;
    }
    if input_len > MAX_INPUT {
        return -2;
    }

    let result = catch_unwind(AssertUnwindSafe(|| {
        let bytes = unsafe { slice::from_raw_parts(input, input_len) };
        let digest = Sha256::digest(bytes);
        let alphabet = b"0123456789abcdef";
        for (i, byte) in digest.iter().enumerate() {
            unsafe {
                *output.add(i * 2) = alphabet[(byte >> 4) as usize];
                *output.add(i * 2 + 1) = alphabet[(byte & 0x0f) as usize];
            }
        }
        64
    }));

    result.unwrap_or(-3)
}


#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn sha256_known_vector() {
        let input = b"abc";
        let mut output = [0u8; 64];
        let status = unsafe {
            devos_sha256_hex(input.as_ptr(), input.len(), output.as_mut_ptr(), output.len())
        };
        assert_eq!(status, 64);
        assert_eq!(
            std::str::from_utf8(&output).unwrap(),
            "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad"
        );
    }

    #[test]
    fn rejects_insufficient_output_buffer() {
        let input = b"x";
        let mut output = [0u8; 63];
        let status = unsafe {
            devos_sha256_hex(input.as_ptr(), input.len(), output.as_mut_ptr(), output.len())
        };
        assert_eq!(status, -1);
    }
}
