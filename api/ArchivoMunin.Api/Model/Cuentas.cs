namespace ArchivoMunin.Api.Model;

/// <summary>
/// Una cuenta interna del panel (D-23). No es un dato publicable: no tiene fuente ni
/// <c>IsDemo</c>, y ninguna ruta pública la devuelve. Se crea y se cambia su contraseña con el
/// comando <c>crear-cuenta</c>.
/// </summary>
public sealed class Account : ITimestamped
{
    public int Id { get; set; }

    /// <summary>El nombre con el que se entra, en minúsculas: letras, cifras, «.», «_» y «-».</summary>
    public required string Username { get; set; }

    /// <summary>El hash de la contraseña (PBKDF2, de PasswordHasher). Nunca la contraseña.</summary>
    public required string PasswordHash { get; set; }

    /// <summary>Una cuenta inactiva no puede entrar y sus sesiones dejan de valer.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Intentos fallidos seguidos. Vuelve a 0 al entrar o al cambiar la contraseña.</summary>
    public int FailedLoginCount { get; set; }

    /// <summary>Hasta cuándo (UTC) no se puede entrar tras demasiados intentos fallidos.</summary>
    public DateTime? LockedUntil { get; set; }

    /// <summary>La última vez (UTC) que se entró con esta cuenta.</summary>
    public DateTime? LastLoginAt { get; set; }

    public List<AccountSession> Sessions { get; } = [];

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Una sesión abierta al entrar. La web guarda el token en una cookie y lo envía a la API en
/// cada petición; la base solo guarda su SHA-256, así que una copia de la base no da acceso.
/// </summary>
public sealed class AccountSession : ITimestamped
{
    public int Id { get; set; }

    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;

    /// <summary>SHA-256 del token, en hexadecimal (64 caracteres). Único.</summary>
    public required string TokenHash { get; set; }

    /// <summary>Cuándo (UTC) deja de valer, aunque no se haya cerrado.</summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>Cuándo (UTC) se cerró o se anuló. Una sesión revocada no vuelve a valer.</summary>
    public DateTime? RevokedAt { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
