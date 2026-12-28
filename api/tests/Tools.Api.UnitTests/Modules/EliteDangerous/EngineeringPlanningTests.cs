using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class EngineeringPlanningTests
{
    private static readonly List<Blueprint> Blueprints =
    [
        new("Frame Shift Drive", "Increased FSD Range", false, ["fsd_longrange"],
            [.. Enumerable.Range(1, 5).Select(grade => new BlueprintGrade(grade, [], [], []))]),
        new("Frame Shift Drive", "Mass Manager", true, ["special_fsd_heavy"], [new BlueprintGrade(null, [], [], [])]),
        new("Shield Cell Bank", "Rapid Charge", false, ["shieldcellbank_rapid"],
            [.. Enumerable.Range(1, 4).Select(grade => new BlueprintGrade(grade, [], [], []))])
    ];

    [Theory]
    [InlineData("int_hyperdrive_overcharge_size7_class5", "Frame Shift Drive")]
    [InlineData("hpt_pulselaser_fixed_small", "Pulse Laser")]
    [InlineData("hpt_pulselaserburst_gimbal_medium", "Burst Laser")]
    [InlineData("Explorer_NX_Armour_Grade1", "Armour")]
    [InlineData("int_engine_size7_class2", "Thrusters")]
    [InlineData("int_guardianpowerplant_size6", null)]
    [InlineData("int_stellarbodydiscoveryscanner_advanced", null)]
    public void Type_de_plans_d_un_module(string module, string? target) => Assert.Equal(target, EngineeringTargets.Of(module));

    [Fact]
    public void Flotte_nomme_les_modules_et_reconnait_l_amelioration_actuelle()
    {
        var engineering = new ModuleEngineering(1, "FSD_LongRange", 5, 1, "Felicity Farseer", 300100, "special_fsd_heavy", []);
        var ship = new CommanderShip(13, "explorer_nx", null, "HU-20E",
            [new ShipModule("FrameShiftDrive", "int_hyperdrive_overcharge_size7_class5", engineering), new ShipModule("Slot01", "int_unknown", null)],
            DateTime.UtcNow);
        var state = new CommanderState("F1", "Test", null, null, null, null, [ship, ship with { ShipId = 6, Modules = null }]);
        var modules = new Dictionary<string, ModuleInfo>
        {
            ["int_hyperdrive_overcharge_size7_class5"] = new("int_hyperdrive_overcharge_size7_class5", "Frame Shift Drive (SCO)", "Nom français", "standard", 7, "A", null)
        };

        var fleet = EngineeringFleet.Of(state, modules, new BlueprintIndex(Blueprints));

        var fsd = fleet.Ships[0].Modules![0];
        Assert.Equal(("Frame Shift Drive (SCO)", "Frame Shift Drive", "Increased FSD Range", "Mass Manager"),
            (fsd.Name, fsd.Target, fsd.Blueprint, fsd.Experimental));
        Assert.Equal((null, null), (fleet.Ships[0].Modules![1].Name, fleet.Ships[0].Modules![1].Target));
        Assert.Null(fleet.Ships[1].Modules);
    }

    [Theory]
    [InlineData("Increased FSD Range", new[] { 0, 0, 1, 2, 4 }, "Mass Manager", null)]
    [InlineData(null, new[] { 0, 0, 0, 0, 0 }, "Mass Manager", null)]
    [InlineData("Increased FSD Range", new[] { 0, 0, 0, 0, 0 }, null, "Choisir au moins un grade.")]
    [InlineData("Increased FSD Range", new[] { 1, 1, 1 }, null, "Il faut un nombre d'essais entre 0 et 50 pour chacun des 5 grades.")]
    [InlineData("Inconnu", new[] { 1, 0, 0, 0, 0 }, null, "Plan inconnu : Frame Shift Drive / Inconnu.")]
    [InlineData(null, new[] { 0, 0, 0, 0, 0 }, null, "Choisir un plan ou un expérimental.")]
    public void Ligne_de_wishlist_verifiee_contre_les_plans(string? blueprint, int[] rolls, string? experimental, string? problem)
    {
        var line = new NewWishlistLine("F1", 13, "FrameShiftDrive", "int_hyperdrive_overcharge_size7_class5", "Frame Shift Drive",
            blueprint, [.. rolls], experimental);

        Assert.Equal(problem, line.Problem(new BlueprintIndex(Blueprints)));
    }

    [Fact]
    public void Ligne_refusee_sur_un_grade_absent_ou_un_module_d_un_autre_type()
    {
        var rapidCharge = new NewWishlistLine("F1", null, null, null, "Shield Cell Bank", "Rapid Charge", [0, 0, 0, 1, 1], null);
        var wrongModule = new NewWishlistLine("F1", 13, "Slot01", "int_shieldcellbank_size4_class5", "Frame Shift Drive",
            "Increased FSD Range", [1, 0, 0, 0, 0], null);

        Assert.Equal("Le plan Rapid Charge n'a pas de grade 5.", rapidCharge.Problem(new BlueprintIndex(Blueprints)));
        Assert.Equal("Le module int_shieldcellbank_size4_class5 ne prend pas les plans « Frame Shift Drive ».", wrongModule.Problem(new BlueprintIndex(Blueprints)));
    }
}
