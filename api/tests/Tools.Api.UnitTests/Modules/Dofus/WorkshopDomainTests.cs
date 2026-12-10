using Tools.Api.Modules.Core.Common.Application.Exceptions;
using Tools.Api.Modules.Dofus.Workshops.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Dofus;

public sealed class WorkshopDomainTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    [InlineData("1234567890123456789012345678901")]
    public void Un_nom_d_atelier_vide_ou_trop_long_est_refuse(string? name)
    {
        Assert.Throws<AppException>(() => Workshop.Create(name));
    }

    [Fact]
    public void Modifier_un_atelier_garde_actif_et_epingle_absents()
    {
        var workshop = Workshop.Rehydrate(1, "A", false, true);

        workshop.Update("B", null, null);

        Assert.Equal("B", workshop.Name);
        Assert.False(workshop.Active);
        Assert.True(workshop.Pinned);
    }

    [Theory]
    [InlineData("#abc")]
    [InlineData("#A1b2C3")]
    public void Une_couleur_hexadecimale_est_acceptee(string color)
    {
        Assert.Equal(color, WorkshopTag.Create("Feu", color).Color);
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#abcd")]
    [InlineData(" #abc")]
    [InlineData(null)]
    public void Une_couleur_invalide_est_refusee(string? color)
    {
        Assert.Throws<AppException>(() => WorkshopTag.Create("Feu", color));
    }

    [Fact]
    public void Le_nom_d_un_tag_est_mesure_avant_d_etre_nettoye()
    {
        Assert.Equal("Feu", WorkshopTag.Create(" Feu ", "#fff").Name);
        Assert.Throws<AppException>(() => WorkshopTag.Create(" " + new string('y', 20), "#fff"));
    }

    // Objet 1 fabriqué 3 fois : 2 × ingrédient 10 (crafté : 4 × ingrédient 20 chacun) et 5 × ingrédient 30.
    [Fact]
    public void Les_quantites_requises_se_multiplient_jusqu_a_l_objet()
    {
        var direct = new WorkshopIngredientNode(100, 10, null);
        var subCraft = new WorkshopIngredientNode(101, 20, 100);
        var other = new WorkshopIngredientNode(102, 30, null);
        var removed = new WorkshopIngredientNode(103, 40, null);
        var quantities = new WorkshopQuantities(
            1, 3,
            new[] { direct, subCraft, other, removed }.ToDictionary(node => node.Id),
            new Dictionary<(long, long), long> { [(1, 10)] = 2, [(1, 30)] = 5, [(10, 20)] = 4 });

        Assert.Equal(6, quantities.Required(direct));
        Assert.Equal(24, quantities.Required(subCraft));
        Assert.Equal(4, quantities.PerCraft(subCraft));
        Assert.Equal(15, quantities.Required(other));
        Assert.Equal(0, quantities.Required(removed));
    }
}
