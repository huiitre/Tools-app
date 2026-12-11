using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Dofus.Workshops.Domain;

// Atelier : une liste d'objets à fabriquer, propre à un utilisateur et à une version du jeu.
public sealed class Workshop
{
    private const int NameMaxLength = 30;

    public long? Id { get; }
    public string Name { get; private set; }
    public bool Active { get; private set; }
    public bool Pinned { get; private set; }

    private Workshop(long? id, string name, bool active, bool pinned)
    {
        Id = id;
        Name = name;
        Active = active;
        Pinned = pinned;
    }

    public static Workshop Rehydrate(long id, string name, bool active, bool pinned) => new(id, name, active, pinned);

    // Un atelier naît actif et non épinglé. Le nom est gardé tel quel, espaces compris.
    public static Workshop Create(string? name) => new(null, ValidName(name), true, false);

    // Le nom est toujours exigé ; actif et épinglé à null restent inchangés.
    public void Update(string? name, bool? active, bool? pinned)
    {
        Name = ValidName(name);
        Active = active ?? Active;
        Pinned = pinned ?? Pinned;
    }

    private static string ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw AppException.Validation("WORKSHOP_NAME_REQUIRED", "Le nom de l'atelier ne peut pas être vide.");
        if (name.Length > NameMaxLength)
            throw AppException.Validation("WORKSHOP_NAME_TOO_LONG", "Le nom de l'atelier ne peut pas dépasser 30 caractères.");
        return name;
    }
}
