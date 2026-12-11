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
    private static (WorkshopQuantities Quantities, WorkshopIngredientNode Direct, WorkshopIngredientNode SubCraft, WorkshopIngredientNode Other, WorkshopIngredientNode Removed) Tree(
        long directObtained = 0, long subObtained = 0, long otherObtained = 0)
    {
        var direct = new WorkshopIngredientNode(100, 10, null, directObtained);
        var subCraft = new WorkshopIngredientNode(101, 20, 100, subObtained);
        var other = new WorkshopIngredientNode(102, 30, null, otherObtained);
        var removed = new WorkshopIngredientNode(103, 40, null, 0);
        var quantities = new WorkshopQuantities(
            1, 3,
            new[] { direct, subCraft, other, removed }.ToDictionary(node => node.Id),
            new Dictionary<(long, long), long> { [(1, 10)] = 2, [(1, 30)] = 5, [(10, 20)] = 4 });
        return (quantities, direct, subCraft, other, removed);
    }

    [Fact]
    public void Les_quantites_requises_se_multiplient_jusqu_a_l_objet()
    {
        var (quantities, direct, subCraft, other, removed) = Tree();

        Assert.Equal(6, quantities.Required(direct));
        Assert.Equal(24, quantities.Required(subCraft));
        Assert.Equal(4, quantities.PerCraft(subCraft));
        Assert.Equal(15, quantities.Required(other));
        Assert.Equal(0, quantities.Required(removed));
        Assert.True(quantities.IsCrafted(direct));
        Assert.False(quantities.IsCrafted(subCraft));
    }

    [Fact]
    public void La_quantite_obtenue_est_plafonnee_par_les_crafts_obtenus_du_parent()
    {
        var (quantities, _, subCraft, other, _) = Tree(directObtained: 2);

        Assert.Equal(15, quantities.CappedObtained(other, 99));
        Assert.Equal(8, quantities.CappedObtained(subCraft, 99));
        Assert.Equal(3, quantities.CappedObtained(subCraft, 3));
        Assert.Throws<AppException>(() => quantities.CappedObtained(other, -1));
    }

    [Fact]
    public void Changer_la_quantite_reajuste_les_obtenus()
    {
        var (quantities, _, _, _, _) = Tree(directObtained: 6, subObtained: 20, otherObtained: 10);

        var changes = quantities.ObtainedAfterQuantityChange(1);

        // Crafté : 6 × 1 / 3 ; sous-ingrédient : besoin 8 ; autre : besoin 5.
        Assert.Equal(new Dictionary<long, long> { [100] = 2, [101] = 8, [102] = 5 }, changes);
        Assert.Empty(Tree(otherObtained: 10).Quantities.ObtainedAfterQuantityChange(4));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void Une_quantite_d_objet_nulle_ou_negative_est_refusee(long quantity)
    {
        Assert.Throws<AppException>(() => WorkshopQuantities.ValidateItemQuantity(quantity));
    }

    [Theory]
    [InlineData("https://d-bk.net/fr/d/1VO4I", "Dofus Book 1VO4I")]
    [InlineData("https://www.dofusbook.net/fr/equipement/22257026-db/objets", "Dofus Book 22257026")]
    [InlineData("https://www.dofusbook.net/fr/equipement/22257026-terre-iop/objets/", "Dofus Book terre iop")]
    [InlineData("http://dofusbook.net/fr/equipement/private/22257026-terre-199-clem/objets", "Dofus Book terre 199 clem")]
    public void Le_libelle_d_un_lien_dofusbook_vient_de_son_url(string url, string label)
    {
        Assert.Equal(label, WorkshopLinks.ResolveLabel(WorkshopLinkSource.DOFUSBOOK, url));
    }

    [Theory]
    [InlineData(WorkshopLinkSource.DOFUSBOOK, "https://d-bk.net/fr/d/1VO4I ")]
    [InlineData(WorkshopLinkSource.DOFUSBOOK, "https://www.dofusbook.net/fr/equipement/22257026-db")]
    [InlineData(WorkshopLinkSource.CUSTOM, "ftp://a.fr")]
    [InlineData(WorkshopLinkSource.CUSTOM, "a.fr")]
    [InlineData(WorkshopLinkSource.CUSTOM, "https://a.fr/un chemin")]
    [InlineData(WorkshopLinkSource.CUSTOM, "")]
    public void Un_lien_mal_forme_est_refuse(WorkshopLinkSource source, string url)
    {
        Assert.Throws<AppException>(() => WorkshopLinks.ResolveLabel(source, url));
    }

    [Fact]
    public void Un_lien_personnalise_a_son_url_pour_libelle_et_se_modifie_sans_espaces()
    {
        Assert.Equal(" https://a.fr/x ", WorkshopLinks.ResolveLabel(WorkshopLinkSource.CUSTOM, " https://a.fr/x "));
        Assert.Equal(("https://a.fr", "A"), WorkshopLinks.Edit(WorkshopLinkSource.CUSTOM, " https://a.fr ", " A "));
        Assert.Throws<AppException>(() => WorkshopLinks.Edit(WorkshopLinkSource.CUSTOM, "https://a.fr", " "));
        Assert.Throws<AppException>(() => WorkshopLinks.ParseSource("custom"));
    }
}

