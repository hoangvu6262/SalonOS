using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SalonOS.Application.Abstractions.Authentication;

namespace SalonOS.Infrastructure.Authentication;

internal sealed class PasswordService : IPasswordService
{
    private const int Pbkdf2Iterations = 210_000;
    private readonly PasswordHasher<PasswordService> hasher = new(
        Options.Create(new PasswordHasherOptions { IterationCount = Pbkdf2Iterations }));
    private readonly string dummyHash;

    public PasswordService() => dummyHash = Hash(Guid.NewGuid().ToString());

    public string Hash(string password) => hasher.HashPassword(this, password);

    public bool Verify(string password, string? storedHash)
    {
        // Do the same password work for an unknown or unenrolled account.
        var result = hasher.VerifyHashedPassword(this, storedHash ?? dummyHash, password);
        return storedHash is not null && result != PasswordVerificationResult.Failed;
    }
}
