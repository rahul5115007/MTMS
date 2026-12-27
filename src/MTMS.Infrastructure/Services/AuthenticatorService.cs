
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

using MTMS.Application.Interfaces;

namespace MTMS.Infrastructure.Services;

public class AuthenticatorService : IAuthenticatorService
{
    private const int SecretLength = 20;
    private const int CodeLength = 6;
    private const int TimeStepSeconds = 30;

    public string GenerateSecret()
    {
        var secret = RandomNumberGenerator.GetBytes(SecretLength);

        return Base32Encode(secret);
    }

    public string GenerateSetupUri(
        string email,
        string secret,
        string issuer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);
        ArgumentException.ThrowIfNullOrWhiteSpace(issuer);

        var accountName = Uri.EscapeDataString(email);
        var issuerName = Uri.EscapeDataString(issuer);

        var label = $"{issuerName}:{accountName}";

        return
            $"otpauth://totp/{label}" +
            $"?secret={secret}" +
            $"&issuer={issuerName}" +
            $"&algorithm=SHA1" +
            $"&digits={CodeLength}" +
            $"&period={TimeStepSeconds}";
    }

    public bool VerifyCode(
        string secret,
        string code)
    {
        return GetMatchingTimeStep(secret, code) is not null;
    }

    public long? GetMatchingTimeStep(
        string secret,
        string code)
    {
        if (string.IsNullOrWhiteSpace(secret) ||
            string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        if (code.Length != CodeLength ||
            !code.All(char.IsAsciiDigit))
        {
            return null;
        }

        byte[] secretBytes;

        try
        {
            secretBytes = Base32Decode(secret);
        }
        catch (FormatException)
        {
            return null;
        }

        var currentCounter =
            DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            / TimeStepSeconds;

        for (long offset = -1; offset <= 1; offset++)
        {
            var matchedCounter = currentCounter + offset;

            if (matchedCounter < 0)
            {
                continue;
            }

            var expectedCode = GenerateCode(
                secretBytes,
                matchedCounter);

            if (CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(expectedCode),
                    Encoding.ASCII.GetBytes(code)))
            {
                return matchedCounter;
            }
        }

        return null;
    }

    private static string GenerateCode(
        byte[] secret,
        long counter)
    {
        var counterBytes = BitConverter.GetBytes(counter);

        if (BitConverter.IsLittleEndian)
        {
            Array.Reverse(counterBytes);
        }

        using var hmac = new HMACSHA1(secret);

        var hash = hmac.ComputeHash(counterBytes);

        var offset = hash[^1] & 0x0F;

        var binaryCode =
            ((hash[offset] & 0x7F) << 24) |
            ((hash[offset + 1] & 0xFF) << 16) |
            ((hash[offset + 2] & 0xFF) << 8) |
            (hash[offset + 3] & 0xFF);

        var otp = binaryCode % 1_000_000;

        return otp.ToString(
            "D6",
            CultureInfo.InvariantCulture);
    }

    private static string Base32Encode(byte[] data)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        var result = new StringBuilder();

        var buffer = 0;
        var bitsLeft = 0;

        foreach (var value in data)
        {
            buffer = (buffer << 8) | value;
            bitsLeft += 8;

            while (bitsLeft >= 5)
            {
                result.Append(
                    alphabet[(buffer >> (bitsLeft - 5)) & 31]);

                bitsLeft -= 5;
            }
        }

        if (bitsLeft > 0)
        {
            result.Append(
                alphabet[(buffer << (5 - bitsLeft)) & 31]);
        }

        return result.ToString();
    }

    private static byte[] Base32Decode(string value)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

        var normalized = value
            .Trim()
            .TrimEnd('=')
            .ToUpperInvariant();

        var result = new List<byte>();

        var buffer = 0;
        var bitsLeft = 0;

        foreach (var character in normalized)
        {
            var index = alphabet.IndexOf(character);

            if (index < 0)
            {
                throw new FormatException(
                    "Invalid Base32 secret.");
            }

            buffer = (buffer << 5) | index;
            bitsLeft += 5;

            if (bitsLeft >= 8)
            {
                result.Add(
                    (byte)((buffer >> (bitsLeft - 8)) & 0xFF));

                bitsLeft -= 8;
            }
        }

        return result.ToArray();
    }
}
