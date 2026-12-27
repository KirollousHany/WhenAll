namespace WhenAll.Application.Interfaces.Infrastructure;

// Interface Segregation: isolates cryptographic hashing and constant-time comparison for random edit keys.
public interface ISecretHasher
{
    string Hash(string rawSecret);
    bool Verify(string rawSecret, string storedHash);
}
