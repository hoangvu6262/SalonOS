using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using SalonOS.Application.Gmail;

namespace SalonOS.Infrastructure.Gmail;

public sealed class GmailProtection(IDataProtectionProvider keys)
{
    private IDataProtector Token(Guid org, Guid id) => keys.CreateProtector("gmail.refresh.v1", org.ToString(), id.ToString());
    public string Seal(Guid org, Guid id, string secret) => Token(org, id).Protect(secret);
    public string? Open(Guid org, Guid id, string secret)
    {
        try { return Token(org, id).Unprotect(secret); }
        catch (CryptographicException) { return null; }
    }
    private IDataProtector Consent => keys.CreateProtector("gmail.oauth.v1");
    public string Write(Challenge state) => Consent.Protect(JsonSerializer.Serialize(state));
    public Challenge? Read(string state)
    {
        try { return JsonSerializer.Deserialize<Challenge>(Consent.Unprotect(state)); }
        catch (Exception e) when (e is CryptographicException or JsonException or FormatException) { return null; }
    }
}
