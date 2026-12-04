using Microsoft.AspNetCore.Authorization;

namespace ArchivoMunin.Api.Panel;

/// <summary>Marca una ruta de escritura que debe poder usarse sin sesión. Hoy, solo entrar.</summary>
public sealed class AnonymousWriteMetadata;

/// <summary>
/// La comprobación de arranque del cerrado por defecto (D-23): si una ruta que no es de
/// lectura (GET o HEAD) queda abierta sin sesión, la API no arranca.
/// </summary>
public static class EndpointGuard
{
    private static readonly HashSet<string> ReadMethods = new(StringComparer.OrdinalIgnoreCase) { "GET", "HEAD" };

    /// <summary>Abre una ruta de escritura sin sesión, a propósito y a la vista.</summary>
    public static TBuilder AllowAnonymousWrite<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.AllowAnonymous().WithMetadata(new AnonymousWriteMetadata());

    /// <summary>Las rutas que escriben, o aceptan cualquier método, y no piden sesión sin estar marcadas.</summary>
    public static List<string> OpenWrites(IEndpointRouteBuilder app) =>
        app.DataSources
            .SelectMany(source => source.Endpoints)
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Where(endpoint => endpoint.Metadata.GetMetadata<AnonymousWriteMetadata>() is null)
            .Select(endpoint => (Endpoint: endpoint, Methods: endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? []))
            .Where(route => route.Methods.Count == 0 || route.Methods.Any(method => !ReadMethods.Contains(method)))
            .Select(route =>
                $"{(route.Methods.Count == 0 ? "cualquier método" : string.Join("/", route.Methods))} {route.Endpoint.RoutePattern.RawText}")
            .ToList();
}
