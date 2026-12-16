namespace SalonOS.Domain.Authentication;

public static class AccountEmail
{
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
