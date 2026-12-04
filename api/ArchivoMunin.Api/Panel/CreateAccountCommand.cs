using System.Text;
using ArchivoMunin.Api.Model;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// <c>crear-cuenta nombre</c>: crea una cuenta del panel o cambia su contraseña (D-21). La
/// contraseña se pide por el terminal, sin mostrarla, y solo se guarda su hash: no pasa por el
/// <c>.env</c>, los argumentos ni el registro.
/// </summary>
public static class CreateAccountCommand
{
    public const string Name = "crear-cuenta";

    public const string Usage = "Uso: dotnet run --project api/ArchivoMunin.Api -- crear-cuenta nombre-de-usuario";

    /// <summary>Devuelve el código de salida: 0 si se ha guardado y 1 si no se ha cambiado nada.</summary>
    public static async Task<int> RunAsync(MuninDbContext db, string requestedUsername)
    {
        var username = Accounts.NormalizeUsername(requestedUsername);
        if (!Accounts.IsValidUsername(username))
        {
            Console.Error.WriteLine(
                "El nombre de usuario necesita de 3 a 64 caracteres: letras sin tilde, cifras, «.», «_» o «-». No se ha cambiado nada.");
            return 1;
        }

        var pending = (await db.Database.GetPendingMigrationsAsync()).ToList();
        await db.Database.MigrateAsync();
        Console.WriteLine(pending.Count == 0
            ? "Migraciones: la base ya estaba al día."
            : $"Migraciones aplicadas: {string.Join(", ", pending)}.");

        var existing = await db.Accounts.SingleOrDefaultAsync(a => a.Username == username);
        Console.WriteLine(existing is null
            ? $"Se va a crear la cuenta «{username}»."
            : $"La cuenta «{username}» ya existe: se va a cambiar su contraseña.");

        var password = ReadSecret($"Contraseña (de {Accounts.MinPasswordLength} a {Accounts.MaxPasswordLength} caracteres; no se muestra): ");
        if (password is null)
        {
            Console.Error.WriteLine("No ha llegado ninguna contraseña. No se ha cambiado nada.");
            return 1;
        }

        if (Accounts.PasswordProblem(password) is { } problem)
        {
            Console.Error.WriteLine($"{problem} No se ha cambiado nada.");
            return 1;
        }

        if (ReadSecret("Repítela: ") != password)
        {
            Console.Error.WriteLine("Las dos contraseñas no coinciden. No se ha cambiado nada.");
            return 1;
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        if (existing is null)
        {
            var account = new Account { Username = username, PasswordHash = "" };
            account.PasswordHash = Accounts.Hasher.HashPassword(account, password);
            db.Accounts.Add(account);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // Otra ejecución la ha creado mientras se escribía la contraseña.
                Console.Error.WriteLine($"La cuenta «{username}» se acaba de crear desde otro sitio. No se ha cambiado nada: vuelve a ejecutar el comando para cambiar su contraseña.");
                return 1;
            }

            await transaction.CommitAsync();
            Console.WriteLine($"Cuenta «{username}» creada. Ya puede entrar en /panel.");
            return 0;
        }

        // Cambiar la contraseña también desbloquea la cuenta, la deja activa y cierra sus
        // sesiones abiertas: quien tuviera la anterior pierde el acceso.
        var now = DateTime.UtcNow;
        existing.PasswordHash = Accounts.Hasher.HashPassword(existing, password);
        existing.FailedLoginCount = 0;
        existing.LockedUntil = null;
        existing.IsActive = true;
        var closed = await db.AccountSessions
            .Where(s => s.AccountId == existing.Id && s.RevokedAt == null && s.ExpiresAt > now)
            .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.RevokedAt, now).SetProperty(s => s.UpdatedAt, now));
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine(
            $"Contraseña de «{username}» cambiada. La cuenta queda activa y desbloqueada. Sesiones cerradas: {closed}.");
        return 0;
    }

    /// <summary>
    /// Lee una línea sin mostrarla. Con la entrada redirigida (un script o una prueba), la lee
    /// tal cual. Devuelve null si la entrada se acaba antes.
    /// </summary>
    private static string? ReadSecret(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            var line = Console.ReadLine();
            Console.WriteLine();
            return line;
        }

        var text = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            switch (key.Key)
            {
                case ConsoleKey.Enter:
                    Console.WriteLine();
                    return text.ToString();
                case ConsoleKey.Backspace:
                    if (text.Length > 0)
                    {
                        text.Length--;
                    }

                    break;
                default:
                    if (!char.IsControl(key.KeyChar))
                    {
                        text.Append(key.KeyChar);
                    }

                    break;
            }
        }
    }
}
