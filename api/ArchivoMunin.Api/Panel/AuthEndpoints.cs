using System.Globalization;
using System.Security.Claims;
using ArchivoMunin.Api.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>Lo que envía la web para entrar.</summary>
public sealed record LoginRequest(string? Username, string? Password);

/// <summary>Una sesión recién abierta. El token solo se ve aquí: la base guarda su hash.</summary>
public sealed record LoginResponse(string Token, DateTime ExpiresAt, string Username);

/// <summary>La sesión con la que llega la petición.</summary>
public sealed record SessionResponse(string Username, DateTime ExpiresAt);

/// <summary>Entrar, consultar la sesión y salir (D-21).</summary>
public static class AuthEndpoints
{
    /// <summary>Una sesión dura 8 horas desde que se abre, se use o no.</summary>
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    /// <summary>Tras estos fallos seguidos, la cuenta se bloquea durante <see cref="LockoutDuration"/>.</summary>
    public const int MaxFailedLogins = 5;

    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    /// <summary>Basta para un nombre y una contraseña de la longitud máxima.</summary>
    private const long MaxLoginBodyBytes = 4 * 1024;

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth");

        // La única escritura sin sesión: sin ella no se podría abrir ninguna.
        auth.MapPost("/login", LogIn)
            .AllowAnonymousWrite()
            .WithMetadata(new RequestSizeLimitAttribute(MaxLoginBodyBytes));

        // Exigen sesión por la política por defecto (SessionAuthentication).
        auth.MapGet("/session", GetSession);
        auth.MapPost("/logout", LogOut);
    }

    /// <summary>
    /// Abre una sesión si el nombre y la contraseña coinciden. Cualquier fallo (cuenta que no
    /// existe, contraseña mala, cuenta desactivada o bloqueada) da la misma respuesta, para no
    /// revelar qué cuentas existen.
    /// </summary>
    private static async Task<IResult> LogIn(
        LoginRequest? request,
        MuninDbContext db,
        HttpContext httpContext,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        // El registro lleva el id de la cuenta, nunca el nombre escrito (podría ser una
        // contraseña tecleada en el campo equivocado), la contraseña ni el token.
        var logger = loggerFactory.CreateLogger("Panel.Entrar");
        var username = Accounts.NormalizeUsername(request?.Username);
        var password = request?.Password ?? "";
        var now = DateTime.UtcNow;

        if (!Accounts.IsValidUsername(username) || password.Length is 0 or > Accounts.MaxPasswordLength)
        {
            Accounts.VerifyDummy(password);
            logger.LogInformation("Entrada rechazada: el nombre o la contraseña no tienen el formato de una cuenta.");
            return Rejected();
        }

        // 1. El intento se cuenta como fallo antes de comprobar la contraseña, en una transacción
        // corta: FOR UPDATE ordena las peticiones en paralelo, así que no pasan de cinco, y el
        // bloqueo de la fila no dura lo que el hash. Si los intentos sobre una cuenta esperasen
        // al hash de los anteriores, dos peticiones a la vez dirían si la cuenta existe.
        Account? account;
        int attempt;
        await using (var reservation = await db.Database.BeginTransactionAsync(cancellationToken))
        {
            account = (await db.Accounts
                .FromSql($"SELECT * FROM accounts WHERE Username = {username} FOR UPDATE")
                .ToListAsync(cancellationToken))
                .SingleOrDefault();

            if (account is null || !account.IsActive || account.LockedUntil > now)
            {
                // Sin nada que escribir, se suelta el bloqueo antes del hash, que es lo que tarda.
                await reservation.RollbackAsync(cancellationToken);
                Accounts.VerifyDummy(password);
                if (account is null)
                {
                    logger.LogInformation("Entrada rechazada: no hay ninguna cuenta con ese nombre.");
                }
                else
                {
                    logger.LogInformation(
                        "Entrada rechazada: la cuenta {Cuenta} está {Estado}.",
                        account.Id,
                        account.IsActive ? "bloqueada por intentos fallidos" : "desactivada");
                }

                return Rejected();
            }

            attempt = account.FailedLoginCount + 1;
            if (attempt >= MaxFailedLogins)
            {
                // El último intento de la tanda bloquea la cuenta por adelantado; si acierta, la
                // desbloquea. Al acabar el bloqueo vuelve a haber cinco intentos.
                account.LockedUntil = now + LockoutDuration;
                account.FailedLoginCount = 0;
            }
            else
            {
                account.FailedLoginCount = attempt;
            }

            await db.SaveChangesAsync(cancellationToken);
            await reservation.CommitAsync(cancellationToken);
        }

        // 2. La contraseña, sin ningún bloqueo. Un fallo ya está contado: también cuenta si la
        // petición se corta aquí.
        var verification = Accounts.Hasher.VerifyHashedPassword(account, account.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            if (attempt >= MaxFailedLogins)
            {
                logger.LogWarning(
                    "Entrada rechazada: contraseña incorrecta. La cuenta {Cuenta} queda bloqueada hasta {Hasta:O} tras {Fallos} fallos seguidos.",
                    account.Id,
                    SessionAuthentication.AsUtc(account.LockedUntil!.Value),
                    MaxFailedLogins);
            }
            else
            {
                logger.LogInformation(
                    "Entrada rechazada: contraseña incorrecta para la cuenta {Cuenta} ({Fallos} de {Maximo} fallos seguidos).",
                    account.Id,
                    attempt,
                    MaxFailedLogins);
            }

            return Rejected();
        }

        // 3. Ha acertado: se descuentan los fallos, se quita el bloqueo y se abre la sesión.
        var passwordHash = verification == PasswordVerificationResult.SuccessRehashNeeded
            ? Accounts.Hasher.HashPassword(account, password)
            : account.PasswordHash;
        var token = SessionTokens.New();
        var expiresAt = WholeSeconds(now + SessionLifetime);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Solo si la contraseña sigue siendo la comprobada y la cuenta sigue activa:
        // crear-cuenta puede haberla cambiado, y cerrado sus sesiones, mientras tanto.
        var accountId = account.Id;
        var checkedHash = account.PasswordHash;
        var updated = await db.Accounts
            .Where(a => a.Id == accountId && a.IsActive && a.PasswordHash == checkedHash)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(a => a.FailedLoginCount, 0)
                    .SetProperty(a => a.LockedUntil, (DateTime?)null)
                    .SetProperty(a => a.LastLoginAt, now)
                    .SetProperty(a => a.PasswordHash, passwordHash)
                    .SetProperty(a => a.UpdatedAt, now),
                cancellationToken);
        if (updated == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogInformation(
                "Entrada rechazada: la contraseña de la cuenta {Cuenta} ha cambiado mientras se comprobaba.",
                accountId);
            return Rejected();
        }

        db.AccountSessions.Add(new AccountSession
        {
            AccountId = accountId,
            TokenHash = SessionTokens.Hash(token),
            ExpiresAt = expiresAt,
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation("Entrada de la cuenta {Cuenta}. La sesión caduca el {Caduca:O}.", accountId, expiresAt);

        // La respuesta lleva el token: que nadie la guarde.
        httpContext.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new LoginResponse(token, SessionAuthentication.AsUtc(expiresAt), account.Username));
    }

    /// <summary>La cuenta y la caducidad de la sesión con la que llega la petición.</summary>
    private static IResult GetSession(ClaimsPrincipal user) =>
        Results.Ok(new SessionResponse(
            user.FindFirstValue(ClaimTypes.Name)!,
            DateTime.Parse(user.FindFirstValue(SessionAuthentication.ExpiresAtClaim)!, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind)));

    /// <summary>Cierra la sesión con la que llega la petición. Su token deja de valer.</summary>
    private static async Task<IResult> LogOut(
        ClaimsPrincipal user,
        MuninDbContext db,
        ILoggerFactory loggerFactory,
        CancellationToken cancellationToken)
    {
        var sessionId = int.Parse(user.FindFirstValue(SessionAuthentication.SessionIdClaim)!, CultureInfo.InvariantCulture);
        var now = DateTime.UtcNow;
        await db.AccountSessions
            .Where(s => s.Id == sessionId && s.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(s => s.RevokedAt, now).SetProperty(s => s.UpdatedAt, now),
                cancellationToken);

        loggerFactory.CreateLogger("Panel.Salir")
            .LogInformation("Sesión {Sesion} de la cuenta {Cuenta} cerrada.", sessionId, user.FindFirstValue(ClaimTypes.NameIdentifier));
        return Results.NoContent();
    }

    private static IResult Rejected() =>
        Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "No se ha podido entrar",
            detail: $"Usuario o contraseña incorrectos, o demasiados intentos seguidos: tras {MaxFailedLogins} fallos, la cuenta se bloquea {LockoutDuration.TotalMinutes:0} minutos.");

    private static DateTime WholeSeconds(DateTime value) => value.AddTicks(-(value.Ticks % TimeSpan.TicksPerSecond));
}
