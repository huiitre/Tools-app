using Tools.Api.Modules.Palworld.Sync.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.Palworld;

// Les 19 Pals vérifiés à la main contre paldb.cc lors de l'écriture de la règle.
public sealed class WorkSuitabilityMaxLevelCalculatorTests
{
    public static TheoryData<string, string, string, string> Cases() => new()
    {
        { "Chikipi", "MonsterFarm", "Collection=1,MonsterFarm=1", "Collection=3,MonsterFarm=4" },
        { "Vixy", "MonsterFarm", "Collection=1,MonsterFarm=1", "Collection=3,MonsterFarm=4" },
        { "Celaray", "Watering", "Watering=1,Transport=1", "Watering=4,Transport=3" },
        { "Tropicaw", "Seeding", "Seeding=5,Collection=5", "Seeding=8,Collection=7" },
        { "Clovee", "Seeding", "Seeding=1,Collection=1", "Seeding=4,Collection=3" },
        { "Robinquill", "Handcraft",
            "Seeding=2,Handcraft=3,Collection=3,Deforest=2,ProductMedicine=1,Transport=2",
            "Seeding=4,Handcraft=5,Collection=5,Deforest=3,ProductMedicine=2,Transport=3" },
        { "Leafan", "Seeding", "Seeding=3,Handcraft=3,Collection=3,Transport=2", "Seeding=5,Handcraft=5,Collection=5,Transport=3" },
        { "Fuack Ignis", "EmitFlame", "EmitFlame=2,Watering=2,Handcraft=1,Transport=1", "EmitFlame=4,Watering=4,Handcraft=3,Transport=2" },
        { "Verdash", "Handcraft",
            "Seeding=4,Handcraft=5,Collection=5,Deforest=3,Transport=3",
            "Seeding=6,Handcraft=7,Collection=7,Deforest=4,Transport=4" },
        { "Vaelet", "MonsterFarm",
            "Seeding=3,Handcraft=3,Collection=3,ProductMedicine=3,Transport=2,MonsterFarm=2",
            "Seeding=5,Handcraft=5,Collection=4,ProductMedicine=4,Transport=3,MonsterFarm=4" },
        { "Icelyn", "Handcraft", "Handcraft=5,ProductMedicine=4,Cool=5,Transport=2", "Handcraft=7,ProductMedicine=6,Cool=7,Transport=3" },
        { "Beegarde", "MonsterFarm",
            "Seeding=2,Handcraft=2,Collection=3,Deforest=2,ProductMedicine=2,Transport=2,MonsterFarm=3",
            "Seeding=4,Handcraft=3,Collection=5,Deforest=3,ProductMedicine=3,Transport=3,MonsterFarm=5" },
        { "Flambelle", "MonsterFarm", "EmitFlame=1,Handcraft=1,Transport=1,MonsterFarm=1", "EmitFlame=3,Handcraft=3,Transport=2,MonsterFarm=3" },
        { "Pengullet", "Watering", "Watering=1,Handcraft=1,Cool=1,Transport=1", "Watering=3,Handcraft=3,Cool=3,Transport=2" },
        { "Quivern Botan", "Seeding",
            "Seeding=5,Handcraft=2,Collection=4,Mining=3,Transport=4",
            "Seeding=7,Handcraft=3,Collection=6,Mining=4,Transport=6" },
        { "Sootseer", "MonsterFarm",
            "EmitFlame=3,Handcraft=3,Collection=2,Mining=3,MonsterFarm=2",
            "EmitFlame=5,Handcraft=5,Collection=3,Mining=4,MonsterFarm=4" },
        { "Lifmunk", "Seeding",
            "Seeding=1,Handcraft=1,Collection=1,Deforest=1,ProductMedicine=1",
            "Seeding=3,Handcraft=3,Collection=3,Deforest=2,ProductMedicine=2" },
        { "Dazzi Noct", "Transport",
            "GenerateElectricity=1,Handcraft=1,ProductMedicine=1,Transport=2",
            "GenerateElectricity=3,Handcraft=3,ProductMedicine=2,Transport=4" },
        { "Jetragon (plafond à 10, pas 12)", "Collection", "Collection=8", "Collection=10" }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void Le_niveau_max_a_4_etoiles_correspond_a_paldb(string pal, string best, string levels, string expected)
    {
        var result = WorkSuitabilityMaxLevelCalculator.ComputeMaxLevels(best, Parse(levels));

        Assert.Equal(Parse(expected), result.ToList());
        Assert.False(string.IsNullOrEmpty(pal));
    }

    [Fact]
    public void Un_pal_sans_aptitude_principale_ne_fait_pas_echouer_le_calcul()
    {
        var result = WorkSuitabilityMaxLevelCalculator.ComputeMaxLevels(null, Parse("Seeding=1,Handcraft=1,Collection=1,Deforest=1"));

        Assert.Equal(4, result.Count);
    }

    private static List<KeyValuePair<string, int>> Parse(string entries) =>
        entries.Split(',')
            .Select(entry => entry.Split('='))
            .Select(parts => new KeyValuePair<string, int>(parts[0], int.Parse(parts[1])))
            .ToList();
}
