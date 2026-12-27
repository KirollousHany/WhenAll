namespace WhenAll.Application.Interfaces.Infrastructure;

// Interface Segregation + Dependency Inversion: generates unguessable cryptographic tokens for links and edit keys.
public interface ICryptoTokenGenerator
{
    string GenerateUrlSafeToken(int byteLength = 32);
}
