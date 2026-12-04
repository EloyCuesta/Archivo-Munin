using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// La autenticación del panel (D-23): la web envía el token de la sesión en
/// <c>Authorization: Bearer</c> y la API lo busca en <c>account_sessions</c>. Toda ruta exige
/// sesión salvo las que se abren con <c>AllowAnonymous</c>: la API está cerrada por defecto.
/// </summary>
public static class SessionAuthentication
{
    public const string Scheme = "Sesion";

    /// <summary>El id de la sesión, para cerrarla.</summary>
    public const string SessionIdClaim = "munin:sesion";

    /// <summary>Cuándo caduca la sesión, en ISO 8601 y UTC.</summary>
    public const string ExpiresAtClaim = "munin:caduca";

    /// <summary>Registra la autenticación por sesión y la política que la exige en toda ruta.</summary>
    public static IServiceCollection AddPanelSecurity(this IServiceCollection services)
    {
        services.AddAuthentication(Scheme)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(Scheme, configureOptions: null);

        // Cerrado por defecto: una ruta sin AllowAnonymous exige una sesión válida, también la
        // que se añada mañana sin pensar en ello.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder(Scheme).RequireAuthenticatedUser().Build());
        return services;
    }

    /// <summary>Una fecha de la base (sin zona) como lo que es: UTC.</summary>
    public static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}

/// <summary>Comprueba el token de cada petición que lo trae y responde 401 si falta o no vale.</summary>
public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    MuninDbContext db)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string BearerPrefix = "Bearer ";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        // El motivo de un fallo no lleva el token: puede acabar en el registro.
        var token = header[BearerPrefix.Length..].Trim();
        if (!SessionTokens.IsWellFormed(token))
        {
            return AuthenticateResult.Fail("El token no tiene la forma de un token de sesión.");
        }

        var tokenHash = SessionTokens.Hash(token);
        var now = DateTime.UtcNow;
        var session = await db.AccountSessions
            .AsNoTracking()
            .Where(s => s.TokenHash == tokenHash && s.RevokedAt == null && s.ExpiresAt > now && s.Account.IsActive)
            .Select(s => new { s.Id, s.AccountId, s.Account.Username, s.ExpiresAt })
            .SingleOrDefaultAsync(Context.RequestAborted);
        if (session is null)
        {
            return AuthenticateResult.Fail("La sesión no existe, ha caducado, se ha cerrado o su cuenta está desactivada.");
        }

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, session.AccountId.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Name, session.Username),
                new Claim(SessionAuthentication.SessionIdClaim, session.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(
                    SessionAuthentication.ExpiresAtClaim,
                    SessionAuthentication.AsUtc(session.ExpiresAt).ToString("O", CultureInfo.InvariantCulture)),
            ],
            Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name));
    }

    /// <summary>401 en Problem Details, en español, con <c>WWW-Authenticate: Bearer</c>.</summary>
    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        var result = await HandleAuthenticateOnceSafeAsync();
        var invalid = result.Failure is not null;

        Response.Headers.WWWAuthenticate = invalid ? "Bearer error=\"invalid_token\"" : "Bearer";
        var problem = invalid
            ? Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "La sesión no vale",
                detail: "La sesión ha caducado, se ha cerrado o no existe. Vuelve a entrar con POST /auth/login.")
            : Results.Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Hace falta una sesión",
                detail: "Esta ruta no es pública: entra con POST /auth/login y envía el token en la cabecera «Authorization: Bearer».");
        await problem.ExecuteAsync(Context);
    }
}
