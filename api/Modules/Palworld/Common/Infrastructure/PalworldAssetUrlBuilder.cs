using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Palworld.Common.Infrastructure;

// URLs publiques des images Palworld, construites par convention de nommage comme pour les autres
// modules : l'existence du fichier n'est pas vérifiée, le CDN ne permet pas de lister un dossier.
public sealed class PalworldAssetUrlBuilder(IOptions<AppOptions> options)
{
    private readonly string palworldBaseUrl = $"{options.Value.AssetsBaseUrl.TrimEnd('/')}/tools_palworld/palworld";

    // Chemin relatif fourni tel quel par l'extracteur (« img/item/AIcore.png »).
    public string FromRelativePath(string relativePath) => $"{palworldBaseUrl}/{relativePath.TrimStart('/')}";

    public string Pal(string tribe) => $"{palworldBaseUrl}/img/pal/{tribe}.png";

    public string Element(string externalCode) => $"{palworldBaseUrl}/img/element/{externalCode}.png";

    public string WorkSuitability(string externalCode) => $"{palworldBaseUrl}/img/workSuitability/{externalCode}.png";

    // Quatre icônes publiées, 01 à 04 : le rang 5 reprend la 04, les rangs négatifs n'en ont pas.
    public string? PassiveSkillRank(int rank) => rank switch
    {
        >= 1 and <= 4 => $"{palworldBaseUrl}/img/passiveSkillRank/{rank:00}.png",
        5 => $"{palworldBaseUrl}/img/passiveSkillRank/04.png",
        _ => null
    };
}
