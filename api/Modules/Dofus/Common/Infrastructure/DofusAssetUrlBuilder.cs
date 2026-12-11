using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Infrastructure;

namespace Tools.Api.Modules.Dofus.Common.Infrastructure;

// URLs des images servies par le CDN des assets, mêmes chemins que l'API Java.
public sealed class DofusAssetUrlBuilder(IOptions<AppOptions> options)
{
    private readonly string baseUrl = $"{options.Value.AssetsBaseUrl.TrimEnd('/')}/tools_dofus";

    // Retro : une seule image SVG par objet, quelle que soit la catégorie ou la résolution.
    // Dofus 3 : un PNG par résolution, X1 = 1x en 64 px, X2 = 2x en 128 px.
    public string Image(string category, long iconId, string resolution, string gameVersionCode)
    {
        if (gameVersionCode == "retro") return $"{baseUrl}/retro/img/items/{iconId}.svg";

        var (folder, size) = resolution == "X2" ? ("2x", 128) : ("1x", 64);
        return $"{baseUrl}/dofus3/img/{category}/{folder}/{iconId}-{size}.png";
    }

    // Têtes de classes et métiers : 64 px en 2x, nommées librement (Head_91, 13…).
    public string Icon(string category, string fileBaseName) =>
        $"{baseUrl}/dofus3/img/{category}/2x/{fileBaseName}-64.png";
}
