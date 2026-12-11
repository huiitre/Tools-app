using Microsoft.Extensions.Options;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Dofus.Breeds.Domain;
using Tools.Api.Modules.Dofus.Common.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Dofus;

// Chemins relevés sur les réponses de l'API Java.
public sealed class DofusAssetUrlBuilderTests
{
    private readonly DofusAssetUrlBuilder builder = new(Options.Create(new AppOptions { AssetsBaseUrl = "https://assets.tools.huiitre.fr/" }));

    [Theory]
    [InlineData("X1", "https://assets.tools.huiitre.fr/tools_dofus/dofus3/img/item/1x/36045-64.png")]
    [InlineData("X2", "https://assets.tools.huiitre.fr/tools_dofus/dofus3/img/item/2x/36045-128.png")]
    public void Une_image_dofus3_depend_de_sa_resolution(string resolution, string expected)
    {
        Assert.Equal(expected, builder.Image("item", 36045, resolution, "dofus3"));
    }

    [Fact]
    public void Une_image_retro_est_un_svg_unique()
    {
        Assert.Equal("https://assets.tools.huiitre.fr/tools_dofus/retro/img/items/42.svg", builder.Image("monster", 42, "X2", "retro"));
    }

    [Fact]
    public void Une_icone_est_en_2x_et_64_px()
    {
        Assert.Equal("https://assets.tools.huiitre.fr/tools_dofus/dofus3/img/class_head/2x/Head_91-64.png", builder.Icon("class_head", "Head_91"));
    }

    [Theory]
    [InlineData(8, BreedSex.Male)]
    [InlineData(9, BreedSex.Female)]
    public void Le_sexe_d_affichage_d_une_classe_vient_de_son_asset_id(long assetId, BreedSex expected)
    {
        Assert.Equal(expected, BreedSexes.DisplayedSexOf(assetId));
    }
}
