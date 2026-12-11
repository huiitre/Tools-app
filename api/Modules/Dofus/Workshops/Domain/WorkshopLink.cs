using System.Text.RegularExpressions;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Workshops.Domain;

public enum WorkshopLinkSource
{
    DOFUSBOOK,
    CUSTOM
}

public sealed record WorkshopLink(long Id, WorkshopLinkSource Source, string Url, string Label);

// Liens d'un atelier : 3 au plus, Dofusbook (formats connus, libellé déduit de l'URL) ou personnalisés (http/https).
public static partial class WorkshopLinks
{
    public const int MaxPerWorkshop = 3;

    public static WorkshopLinkSource ParseSource(string? source)
    {
        if (source is null) throw AppException.Validation("WORKSHOP_LINK_SOURCE_INVALID", "La source du lien est obligatoire.");
        return Enum.GetNames<WorkshopLinkSource>().Contains(source)
            ? Enum.Parse<WorkshopLinkSource>(source)
            : throw AppException.Validation("WORKSHOP_LINK_SOURCE_INVALID", $"Valeur invalide '{source}'. Valeurs acceptées : DOFUSBOOK, CUSTOM.");
    }

    public static AppException LimitReached() =>
        AppException.Validation("WORKSHOP_LINK_LIMIT", "Un atelier ne peut pas avoir plus de 3 liens.");

    // Libellé proposé pour le lien ; un lien personnalisé garde son URL telle quelle.
    public static string ResolveLabel(WorkshopLinkSource source, string? url) => source == WorkshopLinkSource.DOFUSBOOK
        ? DofusbookLabel(url ?? "")
        : ValidateCustom(url ?? "");

    // Modification : URL et titre obligatoires, enregistrés sans les espaces autour.
    public static (string Url, string Label) Edit(WorkshopLinkSource source, string? url, string? label)
    {
        if (string.IsNullOrWhiteSpace(url))
            throw AppException.Validation("WORKSHOP_LINK_URL_REQUIRED", "L'URL ne peut pas être vide.");
        if (string.IsNullOrWhiteSpace(label))
            throw AppException.Validation("WORKSHOP_LINK_LABEL_REQUIRED", "Le titre ne peut pas être vide.");

        ResolveLabel(source, url.Trim());
        return (url.Trim(), label.Trim());
    }

    private static string DofusbookLabel(string url)
    {
        var shortLink = ShortLink().Match(url);
        if (shortLink.Success) return "Dofus Book " + shortLink.Groups[1].Value;

        var privateLink = PrivateLink().Match(url);
        if (privateLink.Success) return "Dofus Book " + privateLink.Groups[2].Value.Replace('-', ' ');

        var publicLink = PublicLink().Match(url);
        if (publicLink.Success)
        {
            var slug = publicLink.Groups[2].Value;
            return "Dofus Book " + (slug.Equals("db", StringComparison.OrdinalIgnoreCase) ? publicLink.Groups[1].Value : slug.Replace('-', ' '));
        }

        throw Invalid(
            "L'URL n'est pas un lien Dofusbook valide. Formats acceptés : " +
            "d-bk.net/fr/d/{code}, " +
            "dofusbook.net/fr/equipement/{id}-{slug}/objets, " +
            "dofusbook.net/fr/equipement/private/{id}-{slug}/objets");
    }

    private static string ValidateCustom(string url)
    {
        var trimmed = url.Trim();
        if (IllegalCharacter().IsMatch(trimmed) || BadEscape().IsMatch(trimmed)) throw Invalid("L'URL n'est pas valide.");
        var scheme = Scheme().Match(trimmed);
        if (!scheme.Success) throw Invalid("Seuls les liens http et https sont autorisés.");
        var isWeb = scheme.Value.Equals("http:", StringComparison.OrdinalIgnoreCase) || scheme.Value.Equals("https:", StringComparison.OrdinalIgnoreCase);
        if (isWeb && trimmed[scheme.Length..].StartsWith("///")) throw Invalid("L'URL n'est pas valide : hôte manquant.");
        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)) throw Invalid("L'URL n'est pas valide.");
        if (!isWeb) throw Invalid("Seuls les liens http et https sont autorisés.");
        if (string.IsNullOrEmpty(uri.Host) || !HostName().IsMatch(uri.Host)) throw Invalid("L'URL n'est pas valide : hôte manquant.");
        return url;
    }

    private static AppException Invalid(string message) => AppException.Validation("WORKSHOP_LINK_INVALID", message);

    // https://d-bk.net/fr/d/1VO4I
    [GeneratedRegex(@"^https?://(?:www\.)?d-bk\.net/fr/d/([A-Za-z0-9]+)/?\z")]
    private static partial Regex ShortLink();

    // https://www.dofusbook.net/fr/equipement/22257026-db/objets
    [GeneratedRegex(@"^https?://(?:www\.)?dofusbook\.net/fr/equipement/([0-9]+)-([^/]+)/objets/?\z")]
    private static partial Regex PublicLink();

    // https://www.dofusbook.net/fr/equipement/private/22257026-terre-199-clem-nevarrk/objets
    [GeneratedRegex(@"^https?://(?:www\.)?dofusbook\.net/fr/equipement/private/([0-9]+)-([^/]+)/objets/?\z")]
    private static partial Regex PrivateLink();

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9+.\-]*:")]
    private static partial Regex Scheme();

    [GeneratedRegex("""[\s"<>\\^`{|}]""")]
    private static partial Regex IllegalCharacter();

    [GeneratedRegex("%(?![0-9A-Fa-f]{2})")]
    private static partial Regex BadEscape();

    // Nom d'hôte en lettres, chiffres, points et tirets, ou adresse IPv6 entre crochets.
    [GeneratedRegex(@"^(?:[A-Za-z0-9.\-]+|\[[0-9A-Fa-f:.]+\])\z")]
    private static partial Regex HostName();
}
