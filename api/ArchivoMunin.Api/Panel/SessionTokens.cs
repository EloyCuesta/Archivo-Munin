using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// Los tokens de sesión: 32 bytes aleatorios en base64url (43 caracteres). La base guarda solo
/// su SHA-256, así que quien lea la base no puede usar las sesiones abiertas (D-23).
/// </summary>
public static class SessionTokens
{
    private const int TokenBytes = 32;
    private const int TokenLength = 43;

    public static string New() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));

    /// <summary>El SHA-256 del token en hexadecimal y minúsculas, como se guarda en la base.</summary>
    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(token)));

    /// <summary>Si el texto tiene la forma de un token. No dice si la sesión existe.</summary>
    public static bool IsWellFormed(string token) =>
        token.Length == TokenLength && Base64Url.IsValid(token, out var decodedLength) && decodedLength == TokenBytes;
}
