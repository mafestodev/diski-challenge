using System.Security.Cryptography;

namespace DiskiChallenge.Core.Services;

public static class RoomToken
{
    public static string Generate() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public static string? Hash(string token)
    {
        if (token.Length != 64) return null;

        Span<byte> bytes = stackalloc byte[32];
        if (Convert.FromHexString(token, bytes, out _, out _) != System.Buffers.OperationStatus.Done)
            return null;

        return Convert.ToHexString(SHA256.HashData(bytes));
    }
}
