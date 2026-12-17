using System.Security.Cryptography;
using System.Text;
using Modaxa.Domain.Exceptions;

namespace Modaxa.Infrastructure.Security;

/// <summary>
/// 256-bit URL-safe, unpredictable, single-use CSRF token support.
/// </summary>
public static class OAuthStateTokens
{
    public static string NewState()
    {
        var random = RandomNumberGenerator.GetBytes(32);
        return Convert.ToBase64String(random)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static string Hash(string state)
    {
        if (state is null || state.Length != 43 ||
            state.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '_')))
        {
            throw new BusinessRuleException("Invalid OAuth state.");
        }

        return Convert.ToHexString(
            SHA256.HashData(Encoding.ASCII.GetBytes(state)));
    }
}
