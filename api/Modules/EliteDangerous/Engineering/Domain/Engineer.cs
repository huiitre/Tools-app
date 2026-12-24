using System.Text.RegularExpressions;

namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

public sealed record GalacticPosition(double X, double Y, double Z)
{
    public static readonly GalacticPosition Sol = new(0, 0, 0);

    public double DistanceTo(GalacticPosition other) =>
        Math.Sqrt(Math.Pow(X - other.X, 2) + Math.Pow(Y - other.Y, 2) + Math.Pow(Z - other.Z, 2));
}

// Ingénieur des données de référence. Discovery : comment en entendre parler ; Meeting : condition de l'invitation.
// UnlockItems : ce qu'il demande pour ouvrir son atelier, vide si ce n'est pas un objet.
public sealed record Engineer(
    string Name,
    string? System,
    string? Base,
    GalacticPosition Position,
    string? Discovery,
    string? Meeting,
    string? Unlock,
    string? Reputation,
    bool PermitRequired,
    bool Odyssey,
    List<BlueprintIngredient> UnlockItems)
{
    // Ceux qui le font connaître, cités dans Discovery sans leur surnom (« Tod McQuinn »).
    public List<string> ReferrersAmong(IEnumerable<Engineer> engineers) =>
    [
        .. engineers
            .Where(other => other.Name != Name && Discovery?.Contains(Regex.Replace(other.Name, " '.*'", "")) == true)
            .Select(other => other.Name)
    ];
}
