using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ArchivoMunin.Api.Model;
using Microsoft.AspNetCore.Identity;

namespace ArchivoMunin.Api.Panel;

/// <summary>Las reglas de las cuentas internas: nombre, contraseña y hash (D-23).</summary>
public static partial class Accounts
{
    public const int MinPasswordLength = 12;
    public const int MaxPasswordLength = 256;

    /// <summary>PBKDF2 con el formato y las iteraciones por defecto de ASP.NET Core Identity.</summary>
    public static readonly PasswordHasher<Account> Hasher = new();

    private static readonly Account DummyAccount = new() { Username = "-", PasswordHash = "-" };

    // Un hash de una contraseña que nadie conoce. Al rechazar una entrada sin cuenta que
    // comprobar, se verifica contra él: así tarda lo mismo que con una cuenta que existe.
    private static readonly Lazy<string> DummyHash = new(() =>
        Hasher.HashPassword(DummyAccount, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))));

    [GeneratedRegex(@"^[a-z0-9._-]{3,64}\z")]
    private static partial Regex UsernamePattern();

    /// <summary>El nombre tal como se guarda: sin espacios a los lados y en minúsculas.</summary>
    public static string NormalizeUsername(string? username) => username?.Trim().ToLowerInvariant() ?? "";

    /// <summary>De 3 a 64 caracteres: letras sin tilde, cifras, «.», «_» y «-».</summary>
    public static bool IsValidUsername(string username) => UsernamePattern().IsMatch(username);

    /// <summary>El motivo por el que una contraseña nueva no vale, o null si vale.</summary>
    public static string? PasswordProblem(string password) => password switch
    {
        _ when string.IsNullOrWhiteSpace(password) => "La contraseña está vacía.",
        { Length: < MinPasswordLength } => $"La contraseña necesita al menos {MinPasswordLength} caracteres.",
        { Length: > MaxPasswordLength } => $"La contraseña no puede pasar de {MaxPasswordLength} caracteres.",
        _ => null,
    };

    /// <summary>Gasta el mismo tiempo que comprobar una contraseña, sin cuenta detrás.</summary>
    public static void VerifyDummy(string password) =>
        Hasher.VerifyHashedPassword(DummyAccount, DummyHash.Value, password);
}
