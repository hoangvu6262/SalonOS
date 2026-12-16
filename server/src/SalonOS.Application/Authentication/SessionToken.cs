using System.Security.Cryptography;
using System.Text;

namespace SalonOS.Application.Authentication;

internal static class SessionToken
{
    private const int ByteCount = 32;
    internal static string Generate() => Convert.ToHexString(RandomNumberGenerator.GetBytes(ByteCount));
    internal static bool HasExpectedLength(string value) => value.Length == ByteCount * 2;
    internal static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
