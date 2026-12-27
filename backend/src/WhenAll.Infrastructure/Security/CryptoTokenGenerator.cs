using System.Security.Cryptography;
using WhenAll.Application.Interfaces.Infrastructure;

namespace WhenAll.Infrastructure.Security;

public sealed class CryptoTokenGenerator : ICryptoTokenGenerator
{
    public string GenerateUrlSafeToken(int byteLength = 32)
    {
        var bytes = RandomNumberGenerator.GetBytes(byteLength);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }
}
