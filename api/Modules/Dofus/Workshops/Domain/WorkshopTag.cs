using System.Text.RegularExpressions;
using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Workshops.Domain;

// Étiquette de couleur qu'un utilisateur pose sur ses ateliers d'une version du jeu.
public sealed partial class WorkshopTag
{
    private const int NameMaxLength = 20;

    public long? Id { get; }
    public string Name { get; private set; }
    public string Color { get; private set; }

    private WorkshopTag(long? id, string name, string color)
    {
        Id = id;
        Name = name;
        Color = color;
    }

    public static WorkshopTag Rehydrate(long id, string name, string color) => new(id, name, color);

    public static WorkshopTag Create(string? name, string? color) => new(null, ValidName(name), ValidColor(color));

    public void Update(string? name, string? color)
    {
        Name = ValidName(name);
        Color = ValidColor(color);
    }

    // Validé avant d'être débarrassé de ses espaces : 20 caractères au plus, espaces compris.
    private static string ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw AppException.Validation("WORKSHOP_TAG_NAME_REQUIRED", "Le nom du tag ne peut pas être vide.");
        if (name.Length > NameMaxLength)
            throw AppException.Validation("WORKSHOP_TAG_NAME_TOO_LONG", "Le nom du tag ne peut pas dépasser 20 caractères.");
        return name.Trim();
    }

    // Couleur hexadécimale à 3 ou 6 chiffres, précédée de #.
    private static string ValidColor(string? color)
    {
        if (string.IsNullOrWhiteSpace(color))
            throw AppException.Validation("WORKSHOP_TAG_COLOR_REQUIRED", "La couleur du tag ne peut pas être vide.");
        if (!HexColor().IsMatch(color))
            throw AppException.Validation("WORKSHOP_TAG_COLOR_INVALID", "La couleur du tag doit être au format hexadécimal.");
        return color.Trim();
    }

    [GeneratedRegex("^#([A-Fa-f0-9]{6}|[A-Fa-f0-9]{3})$")]
    private static partial Regex HexColor();
}
