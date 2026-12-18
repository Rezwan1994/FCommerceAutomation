using System.Security.Cryptography;
using System.Text;
using BizPilotAI.Application.Abstractions;
using Microsoft.Extensions.Options;

namespace BizPilotAI.Infrastructure.Identity;

public sealed class SecurityOptions
{
    public const string SectionName = "Security";
    public string TokenEncryptionKey { get; set; } = "Qm90UGlsb3RBSV8zMkJ5dGVfRW5jcnlwdGlvbl9LZXk=";
    public string KeyVersion { get; set; } = "v1";
}

/// <summary>
/// Encrypts sensitive third-party credentials (such as Meta Page Access Tokens) at rest using AES-256-GCM.
/// </summary>
public sealed class AesGcmSecretProtector : ISecretProtector
{
    private readonly byte[] _key;
    public string CurrentKeyVersion { get; }

    public AesGcmSecretProtector(IOptions<SecurityOptions> options)
    {
        CurrentKeyVersion = options.Value.KeyVersion;
        var raw = Encoding.UTF8.GetBytes(options.Value.TokenEncryptionKey);
        _key = SHA256.HashData(raw); // guarantees 32 bytes for AES-256
    }

    public string Encrypt(string plaintext)
    {
        var nonce = RandomNumberGenerator.GetBytes(AesGcm.NonceByteSizes.MaxSize); // 12 bytes
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[AesGcm.TagByteSizes.MaxSize]; // 16 bytes

        using var aes = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        return $"{CurrentKeyVersion}:{Convert.ToBase64String(nonce)}:{Convert.ToBase64String(tag)}:{Convert.ToBase64String(cipherBytes)}";
    }

    public string Decrypt(string ciphertext)
    {
        var parts = ciphertext.Split(':');
        if (parts.Length != 4)
            throw new CryptographicException("Invalid encrypted secret format.");

        var nonce = Convert.FromBase64String(parts[1]);
        var tag = Convert.FromBase64String(parts[2]);
        var cipherBytes = Convert.FromBase64String(parts[3]);
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(_key, AesGcm.TagByteSizes.MaxSize);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);

        return Encoding.UTF8.GetString(plainBytes);
    }
}
