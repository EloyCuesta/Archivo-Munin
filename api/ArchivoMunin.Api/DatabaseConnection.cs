using MySql.Data.MySqlClient;

namespace ArchivoMunin.Api;

internal static class DatabaseConnection
{
    /// <summary>
    /// Usa ConnectionStrings:Default si existe. Si no, compone la conexión con las
    /// mismas variables MYSQL_* que Docker Compose usa para crear la base.
    /// </summary>
    public static string FromConfiguration(IConfiguration configuration)
    {
        var explicitConnection = configuration.GetConnectionString("Default");
        if (!string.IsNullOrWhiteSpace(explicitConnection))
        {
            return explicitConnection;
        }

        var builder = new MySqlConnectionStringBuilder
        {
            Server = configuration["MYSQL_HOST"] ?? "127.0.0.1",
            Port = uint.TryParse(configuration["MYSQL_PORT"], out var port) ? port : 3306,
            Database = configuration["MYSQL_DATABASE"] ?? "munin",
            UserID = configuration["MYSQL_USER"] ?? "munin",
            Password = configuration["MYSQL_PASSWORD"] ?? string.Empty,
            ConnectionTimeout = 5,
        };

        return builder.ConnectionString;
    }

    /// <summary>A dónde se conecta la API, para el registro. Nunca incluye la contraseña.</summary>
    public static string Describe(IConfiguration configuration)
    {
        var source = string.IsNullOrWhiteSpace(configuration.GetConnectionString("Default"))
            ? "variables MYSQL_*"
            : "ConnectionStrings:Default";
        var target = new MySqlConnectionStringBuilder(FromConfiguration(configuration));
        var password = string.IsNullOrEmpty(target.Password) ? "sin contraseña" : "con contraseña";

        return $"{target.Server}:{target.Port}, base {target.Database}, usuario {target.UserID}, {password} (desde {source})";
    }
}
