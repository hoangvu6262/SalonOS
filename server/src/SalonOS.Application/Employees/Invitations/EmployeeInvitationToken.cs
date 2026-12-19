using System.Security.Cryptography;
using System.Text;

namespace SalonOS.Application.Employees.Invitations;

public static class EmployeeInvitationToken
{
    public const int ByteLength = 32;
    public static string Generate() => Convert.ToHexString(RandomNumberGenerator.GetBytes(ByteLength));
    public static string Digest(string raw) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
}
