using System.Security.Cryptography;
using NSec.Cryptography;

namespace WgConfig.Internal;

internal static class WgKeyGenerator
{
  private static readonly KeyAgreementAlgorithm Algorithm = KeyAgreementAlgorithm.X25519;

  /// <summary>
  /// Генерирует пару ключей WireGuard (приватный и публичный) в формате Base64.
  /// </summary>
  internal static (string PrivateKey, string PublicKey) GenerateKeyPair()
  {
    using var privateKey = Key.Create(Algorithm, new KeyCreationParameters { ExportPolicy = KeyExportPolicies.AllowPlaintextExport });
    var publicKey = privateKey.PublicKey;
    return (
        Convert.ToBase64String(privateKey.Export(KeyBlobFormat.RawPrivateKey)),
        Convert.ToBase64String(publicKey.Export(KeyBlobFormat.RawPublicKey)));
  }

  /// <summary>
  /// Генерирует предварительно разделяемый ключ WireGuard в формате Base64.
  /// </summary>
  internal static string GeneratePresharedKey()
  {
    var bytes = new byte[32];
    RandomNumberGenerator.Fill(bytes);
    return Convert.ToBase64String(bytes);
  }
}
