#nullable enable

using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;

namespace FocusForge.App.Security;

/// <summary>
/// Wraps Windows DPAPI via <see cref="ProtectedData"/> to encrypt and decrypt
/// strings scoped to the current Windows user.
/// </summary>
public sealed class SecureStorageService
{
    private static readonly byte[] EntropyBytes =
        Encoding.UTF8.GetBytes("FocusForge.App.Security.v1");

    /// <summary>
    /// Encrypts a plain-text string using DPAPI (CurrentUser scope).
    /// Returns <c>null</c> if <paramref name="plainText"/> is null/empty or
    /// encryption fails.
    /// </summary>
    public byte[]? EncryptString(string? plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            return null;

        try
        {
            byte[] plainBytes = Encoding.UTF8.GetBytes(plainText);
            return ProtectedData.Protect(plainBytes, EntropyBytes, DataProtectionScope.CurrentUser);
        }
        catch (CryptographicException ex)
        {
            Debug.WriteLine($"[SecureStorageService] Encryption failed: {ex.Message}");
            return null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SecureStorageService] Unexpected encryption error: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Decrypts a DPAPI-protected byte array back to the original string.
    /// Returns an empty string if <paramref name="encrypted"/> is null/empty
    /// or decryption fails.
    /// </summary>
    public string DecryptString(byte[]? encrypted)
    {
        if (encrypted is null || encrypted.Length == 0)
            return string.Empty;

        try
        {
            byte[] plainBytes = ProtectedData.Unprotect(encrypted, EntropyBytes, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (CryptographicException ex)
        {
            Debug.WriteLine($"[SecureStorageService] Decryption failed: {ex.Message}");
            return string.Empty;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[SecureStorageService] Unexpected decryption error: {ex.Message}");
            return string.Empty;
        }
    }
}
