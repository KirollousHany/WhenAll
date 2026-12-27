using System.Security.Cryptography;
using System.Text;
using WhenAll.Application.Interfaces.Infrastructure;

namespace WhenAll.Infrastructure.Security;

// SHA-256 + constant-time compare is ideal for 256-bit cryptographically random edit keys (never user passwords).
public sealed class Sha256SecretHasher : ISecretHasher
{
    public string Hash(string rawSecret)
    {
        var bytes = Encoding.UTF8.GetBytes(rawSecret);
        return Convert.ToHexString(SHA256.HashData(bytes));
    }

    public bool Verify(string rawSecret, string storedHash)
    {
        var computed = Encoding.UTF8.GetBytes(Hash(rawSecret));
        var expected = Encoding.UTF8.GetBytes(storedHash);
        return computed.Length == expected.Length &&
               CryptographicOperations.FixedTimeEquals(computed, expected);
    }
}
