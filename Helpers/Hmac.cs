using System.Security.Cryptography;
using System.Text;

namespace ITransitionTask4.Helpers;

public static class Hmac
{
    private const int KeySizeBytes = 32;

    public static (string KeyHex, string HmacHex) CreateCommitment(string computerMove, long timestampMs)
    {
        var key = RandomNumberGenerator.GetBytes(KeySizeBytes);
        var keyHex = Convert.ToHexStringLower(key);
        var hmacHex = Compute(key, FormatMessage(computerMove, timestampMs));
        return (keyHex, hmacHex);
    }

    public static bool Verify(string keyHex, string computerMove, long timestampMs, string expectedHmacHex)
    {
        try
        {
            var key = Convert.FromHexString(keyHex);
            var expected = Convert.FromHexString(expectedHmacHex);
            var actual = HMACSHA3_512.HashData(key, Encoding.UTF8.GetBytes(FormatMessage(computerMove, timestampMs)));
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string Compute(ReadOnlySpan<byte> key, string message)
    {
        if (!HMACSHA3_512.IsSupported)
            throw new PlatformNotSupportedException("HMAC-SHA3-512 is not supported on this platform.");

        var mac = HMACSHA3_512.HashData(key, Encoding.UTF8.GetBytes(message));
        return Convert.ToHexStringLower(mac);
    }

    private static string FormatMessage(string move, long timestampMs) => $"{timestampMs}:{move}";
}
