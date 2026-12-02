using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api;

/// <summary>
/// Contexto de EF Core. En T01 solo sirve para comprobar la conexión;
/// las tablas llegan con la primera migración (T02).
/// </summary>
public sealed class MuninDbContext(DbContextOptions<MuninDbContext> options) : DbContext(options);
