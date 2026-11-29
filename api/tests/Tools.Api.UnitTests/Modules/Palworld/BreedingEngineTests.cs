using Tools.Api.Modules.Palworld.Breeding.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Palworld;

public sealed class BreedingEngineTests
{
    private static readonly List<BreedingPal> AllPals = BreedingFixtures.AllPals;
    private static readonly List<BreedingExceptionEntry> Exceptions = BreedingFixtures.ValidExceptions;

    // Les trois seules références de breeding.json sans équivalent dans les Pals : WindChimes et
    // WindChimes_Ice (aucun équivalent pak connu), Blueplatypus (casse différente de « BluePlatypus »).
    private static readonly HashSet<string> KnownUnresolvableTribes = ["WindChimes", "WindChimes_Ice", "Blueplatypus"];

    private static BreedingComputation Compute(string tribeA, Gender? genderA, string tribeB, Gender? genderB) =>
        BreedingEngine.Compute(
            BreedingFixtures.ByTribe(tribeA), genderA, BreedingFixtures.ByTribe(tribeB), genderB, Exceptions, AllPals);

    [Fact]
    public void Formule_et_departage_Chikipi_plus_Cawgnito_donne_Tocotoco()
    {
        // Rang cible 2725 : Tocotoco (2730) et Melpaca (2720) sont à 5 ; la priorité de Tocotoco l'emporte.
        Assert.Equal(3080, BreedingFixtures.ByTribe("ChickenPal").CombiRank);
        Assert.Equal(2370, BreedingFixtures.ByTribe("DarkCrow").CombiRank);

        var result = Compute("ChickenPal", null, "DarkCrow", null);

        Assert.Equal(BreedingRule.Formula, result.Rule);
        Assert.Equal(BreedingFixtures.ByTribe("ColorfulBird").Id, result.ChildPalId);
        Assert.Equal(2725, result.FormulaDetails!.TargetRank);
        Assert.Equal(5, result.FormulaDetails.Distance);
    }

    [Fact]
    public void Les_variantes_speciales_ne_sont_pas_des_enfants_de_formule()
    {
        var result = Compute("BluePlatypus_Fire", null, "Garm", null);

        Assert.Equal(BreedingFixtures.ByTribe("FluffyBird").Id, result.ChildPalId);
    }

    [Fact]
    public void Les_enfants_de_combinaisons_fixes_sont_exclus_de_la_formule()
    {
        var result = Compute("BluePlatypus_Fire", null, "BluePlatypus", null);

        Assert.Equal(BreedingFixtures.ByTribe("JellyfishFairy").Id, result.ChildPalId);
    }

    [Fact]
    public void Combinaison_fixe_Mau_plus_Pengullet_donne_Mau_Cryst()
    {
        var result = Compute("Bastet", null, "Penguin", null);

        Assert.Equal(BreedingRule.Exception, result.Rule);
        Assert.Equal(BreedingFixtures.ByTribe("Bastet_Ice").Id, result.ChildPalId);
    }

    [Fact]
    public void Combinaison_sexuee_Katress_male_plus_Wixen_femelle_donne_Wixen_Noct()
    {
        var result = Compute("CatMage", Gender.Male, "FoxMage", Gender.Female);

        Assert.Equal(BreedingRule.Exception, result.Rule);
        Assert.Equal(BreedingFixtures.ByTribe("FoxMage_Dark").Id, result.ChildPalId);
        Assert.Equal(Gender.Male, result.ExceptionParentAGender);
        Assert.Equal(Gender.Female, result.ExceptionParentBGender);
    }

    [Fact]
    public void Combinaison_sexuee_Katress_femelle_plus_Wixen_male_donne_Katress_Ignis()
    {
        var result = Compute("CatMage", Gender.Female, "FoxMage", Gender.Male);

        Assert.Equal(BreedingRule.Exception, result.Rule);
        Assert.Equal(BreedingFixtures.ByTribe("CatMage_Fire").Id, result.ChildPalId);
    }

    [Fact]
    public void Une_combinaison_sexuee_vaut_aussi_parents_inverses()
    {
        var result = Compute("FoxMage", Gender.Female, "CatMage", Gender.Male);

        Assert.Equal(BreedingRule.Exception, result.Rule);
        Assert.Equal(BreedingFixtures.ByTribe("FoxMage_Dark").Id, result.ChildPalId);
    }

    public static TheoryData<string, string, string, string?, string?> ValidBreedingJsonLines()
    {
        var data = new TheoryData<string, string, string, string?, string?>();
        foreach (var e in BreedingFixtures.RawExceptions)
        {
            if (!BreedingFixtures.TribeToId.ContainsKey(e.ParentATribe)
                || !BreedingFixtures.TribeToId.ContainsKey(e.ParentBTribe)
                || !BreedingFixtures.TribeToId.ContainsKey(e.ChildTribe)) continue;

            data.Add(e.ParentATribe, e.ParentBTribe, e.ChildTribe, e.ParentAGenderCode, e.ParentBGenderCode);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ValidBreedingJsonLines))]
    public void Chaque_ligne_resolvable_de_breeding_json_donne_son_enfant(
        string parentA, string parentB, string child, string? genderA, string? genderB)
    {
        var result = Compute(parentA, GenderCodes.FromCode(genderA), parentB, GenderCodes.FromCode(genderB));

        Assert.Equal(BreedingRule.Exception, result.Rule);
        Assert.Equal(BreedingFixtures.ByTribe(child).Id, result.ChildPalId);
    }

    [Fact]
    public void Les_seules_references_invalides_de_breeding_json_sont_les_trois_connues()
    {
        var unresolvable = BreedingFixtures.RawExceptions
            .SelectMany(e => new[] { e.ParentATribe, e.ParentBTribe, e.ChildTribe })
            .Where(tribe => !BreedingFixtures.TribeToId.ContainsKey(tribe))
            .ToHashSet();

        Assert.Equal(KnownUnresolvableTribes.OrderBy(t => t), unresolvable.OrderBy(t => t));
    }

    [Fact]
    public void Le_calcul_direct_et_l_index_donnent_le_meme_resultat_pour_toute_paire()
    {
        var index = BreedingIndexBuilder.BuildAll(AllPals, Exceptions);
        var byId = AllPals.ToDictionary(pal => pal.Id);

        Assert.True(index.Count > 47000, "L'index doit couvrir toutes les paires non ordonnées des 309 espèces.");

        foreach (var pair in index)
        {
            var direct = BreedingEngine.Compute(
                byId[pair.ParentAPalId], pair.ParentAGender, byId[pair.ParentBPalId], pair.ParentBGender, Exceptions, AllPals);

            Assert.True(
                pair.Rule == direct.Rule && pair.ChildPalId == direct.ChildPalId,
                $"Incohérence pour {byId[pair.ParentAPalId].Tribe} + {byId[pair.ParentBPalId].Tribe}");
        }
    }

    [Theory]
    [InlineData(5, 2, 2)]
    [InlineData(6, 2, 3)]
    [InlineData(-5, 2, -3)]
    [InlineData(0, 2, 0)]
    public void La_division_arrondit_vers_le_bas(int dividend, int divisor, int expected)
    {
        Assert.Equal(expected, BreedingEngine.FloorDiv(dividend, divisor));
    }
}
