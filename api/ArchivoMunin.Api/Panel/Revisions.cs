using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using ArchivoMunin.Api.Model;
using ArchivoMunin.Api.Public;
using Microsoft.EntityFrameworkCore;

namespace ArchivoMunin.Api.Panel;

/// <summary>
/// Un cambio del historial tal como lo ve el panel. <c>action</c> es «created», «edited»,
/// «published», «corrected» o «retired»; <c>account</c>, el nombre de la cuenta que lo hizo;
/// <c>changes</c>, cada campo que cambió con su valor antes y después; y
/// <c>rectificationRequestId</c>, la solicitud de rectificación aceptada a la que responde, si
/// hay una (T21, D-43).
/// </summary>
public sealed record PanelRevision(
    int Id,
    string Action,
    string Account,
    string? Reason,
    JsonElement Changes,
    DateTime CreatedAt,
    int? RectificationRequestId);

/// <summary>
/// El historial de cambios del panel (D-25): cada alta, guardado con cambios, publicación,
/// corrección y retirada de una cita, una persona, un partido, un concepto económico (T17) o una
/// declaración de bienes (T20), con la cuenta, la fecha, los
/// campos que cambian y, al corregir o retirar, el motivo. Las rutas lo escriben solo con esta
/// clase y en el mismo guardado que el cambio: entran los dos o ninguno.
/// </summary>
internal static class Revisions
{
    public const int MaxReasonLength = 500;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>La persona de una cita, en el historial.</summary>
    private sealed record PersonValue(int Id, string FullName);

    /// <summary>
    /// Una fuente, en el historial. Basta con sus datos: el panel nunca cambia una fuente que ya
    /// existe, crea otra (D-24).
    /// </summary>
    private sealed record SourceValue(string Url, string Title, string? Publisher, DateOnly? PublishedOn, DateOnly AccessedOn);

    /// <summary>Lo que se compara de una cita: quién la dijo, el texto, la fecha, la fuente, la referencia y el estado.</summary>
    public static Dictionary<string, JsonNode?> Of(Statement statement) => new()
    {
        ["person"] = Node(new PersonValue(statement.Person.Id, statement.Person.FullName)),
        ["text"] = Node(statement.Text),
        ["statedOn"] = Node(statement.StatedOn),
        ["source"] = Node(SourceOf(statement.Source)),
        ["reference"] = Node(statement.Reference),
        ["status"] = Node(DirectoryEditing.StatusName(statement.Status)),
    };

    /// <summary>Lo que se compara de una persona: el nombre, el enlace, su fuente, la referencia y el estado.</summary>
    public static Dictionary<string, JsonNode?> Of(Person person) => new()
    {
        ["fullName"] = Node(person.FullName),
        ["slug"] = Node(person.Slug),
        ["source"] = Node(SourceOf(person.Source)),
        ["reference"] = Node(person.Reference),
        ["status"] = Node(DirectoryEditing.StatusName(person.Status)),
    };

    /// <summary>Lo que se compara de un partido: el nombre, las siglas, el enlace, su fuente, la referencia y el estado.</summary>
    public static Dictionary<string, JsonNode?> Of(Party party) => new()
    {
        ["name"] = Node(party.Name),
        ["shortName"] = Node(party.ShortName),
        ["slug"] = Node(party.Slug),
        ["source"] = Node(SourceOf(party.Source)),
        ["reference"] = Node(party.Reference),
        ["status"] = Node(DirectoryEditing.StatusName(party.Status)),
    };

    /// <summary>
    /// Lo que se compara de un concepto económico (T17): el nombre, la naturaleza, a qué se
    /// refiere, el importe con su moneda y su unidad, la vigencia, la fuente, la referencia y el
    /// estado. El importe va como texto con dos decimales, para que 1000 y 1000.00 sean lo mismo.
    /// </summary>
    public static Dictionary<string, JsonNode?> Of(EconomicConcept concept) => new()
    {
        ["name"] = Node(concept.Name),
        ["nature"] = Node(EconomicConceptText.NatureName(concept.Nature)),
        ["institutionId"] = Node(concept.InstitutionId ?? concept.Institution?.Id),
        ["role"] = Node(concept.Role),
        ["positionId"] = Node(concept.PositionId ?? concept.Position?.Id),
        ["amount"] = Node(concept.Amount?.ToString("0.00", CultureInfo.InvariantCulture)),
        ["currency"] = Node(concept.Currency),
        ["unit"] = Node(EconomicConceptText.UnitName(concept.Unit)),
        ["startsOn"] = Node(concept.StartsOn),
        ["endsOn"] = Node(concept.EndsOn),
        ["source"] = Node(SourceOf(concept.Source)),
        ["reference"] = Node(concept.Reference),
        ["status"] = Node(DirectoryEditing.StatusName(concept.Status)),
    };

    /// <summary>
    /// Lo que se compara de una declaración de bienes (T20): el panel solo la publica o la retira,
    /// así que basta con el estado. Las partidas llegan con <c>cargar-bienes</c> y no cambian aquí.
    /// </summary>
    public static Dictionary<string, JsonNode?> Of(AssetDeclaration declaration) => new()
    {
        ["status"] = Node(DirectoryEditing.StatusName(declaration.Status)),
    };

    /// <summary>
    /// Los campos que difieren entre dos estados del registro, en el JSON que guarda el historial:
    /// <c>{"campo": {"before": …, "after": …}}</c>. Sin <paramref name="before"/> (un alta), los
    /// que tienen valor. Null si no cambia ninguno.
    /// </summary>
    public static string? Changes(IReadOnlyDictionary<string, JsonNode?>? before, IReadOnlyDictionary<string, JsonNode?> after)
    {
        var changes = new JsonObject();
        foreach (var (field, value) in after)
        {
            JsonNode? previous = null;
            before?.TryGetValue(field, out previous);
            if (!JsonNode.DeepEquals(previous, value))
            {
                // Cada nodo solo puede estar en un árbol: se copian.
                changes[field] = new JsonObject { ["before"] = previous?.DeepClone(), ["after"] = value?.DeepClone() };
            }
        }

        return changes.Count == 0 ? null : changes.ToJsonString(Json);
    }

    public static void Add(MuninDbContext db, ClaimsPrincipal user, Statement statement, RevisionAction action, string changes, string? reason)
    {
        var revision = New(user, action, changes, reason);
        revision.Statement = statement;
        db.Revisions.Add(revision);
    }

    public static void Add(MuninDbContext db, ClaimsPrincipal user, Person person, RevisionAction action, string changes, string? reason)
    {
        var revision = New(user, action, changes, reason);
        revision.Person = person;
        db.Revisions.Add(revision);
    }

    public static void Add(MuninDbContext db, ClaimsPrincipal user, Party party, RevisionAction action, string changes, string? reason)
    {
        var revision = New(user, action, changes, reason);
        revision.Party = party;
        db.Revisions.Add(revision);
    }

    public static void Add(MuninDbContext db, ClaimsPrincipal user, EconomicConcept concept, RevisionAction action, string changes, string? reason)
    {
        var revision = New(user, action, changes, reason);
        revision.EconomicConcept = concept;
        db.Revisions.Add(revision);
    }

    public static void Add(MuninDbContext db, ClaimsPrincipal user, AssetDeclaration declaration, RevisionAction action, string changes, string? reason)
    {
        var revision = New(user, action, changes, reason);
        revision.AssetDeclaration = declaration;
        db.Revisions.Add(revision);
    }

    /// <summary>El historial de un registro, del cambio más reciente al más antiguo.</summary>
    public static async Task<List<PanelRevision>> LoadAsync(IQueryable<Revision> revisions, CancellationToken cancellationToken)
    {
        var rows = await revisions
            .AsNoTracking()
            .OrderByDescending(r => r.Id)
            .Select(r => new
            {
                r.Id,
                r.Action,
                r.Account.Username,
                r.Reason,
                r.Changes,
                r.CreatedAt,
                RequestId = r.RectificationRequest == null ? (int?)null : r.RectificationRequest.Id,
            })
            .ToListAsync(cancellationToken);
        return rows
            .Select(r => new PanelRevision(
                r.Id, ActionName(r.Action), r.Username, r.Reason, Parse(r.Changes), SessionAuthentication.AsUtc(r.CreatedAt), r.RequestId))
            .ToList();
    }

    /// <summary>
    /// El motivo de una corrección o una retirada: un párrafo de hasta 500 caracteres. Null si
    /// llega vacío; quien lo exige lo dice con su propio mensaje.
    /// </summary>
    public static string? ReadReason(FormErrors errors, string? value) =>
        DirectoryEditing.ReadParagraph(errors, "reason", value, MaxReasonLength, "El motivo", null);

    /// <summary>La acción tal como la ve el panel.</summary>
    private static string ActionName(RevisionAction action) => action switch
    {
        RevisionAction.Created => "created",
        RevisionAction.Edited => "edited",
        RevisionAction.Published => "published",
        RevisionAction.Corrected => "corrected",
        RevisionAction.Retired => "retired",
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Acción del historial desconocida."),
    };

    private static Revision New(ClaimsPrincipal user, RevisionAction action, string changes, string? reason) => new()
    {
        AccountId = AccountId(user),
        Action = action,
        Reason = reason,
        Changes = changes,
    };

    /// <summary>La cuenta de la sesión. Toda ruta del panel exige una (D-23), así que siempre está.</summary>
    private static int AccountId(ClaimsPrincipal user) => int.Parse(
        DirectoryEditing.AccountId(user)
            ?? throw new InvalidOperationException("La sesión no trae el id de la cuenta."),
        CultureInfo.InvariantCulture);

    private static SourceValue? SourceOf(Source? source) => source is null
        ? null
        : new SourceValue(source.Url, source.Title, source.Publisher, source.PublishedOn, source.AccessedOn);

    private static JsonNode? Node<T>(T value) => JsonSerializer.SerializeToNode(value, Json);

    private static JsonElement Parse(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
