using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Infrastructure;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous.Outfitting;

// Vaisseaux chiffrés par Coriolis lui-même (witness.json, extrait de coriolis-data), à retrouver à l'identique.
public sealed class ShipCalculatorTests
{
    private sealed record WitnessModule(string Slot, string Module, string? Blueprint, int Grade, string? Special);

    private sealed record WitnessBuild(string Ship, List<WitnessModule> Modules, Dictionary<string, double> Expected);

    private sealed record Witness(List<OutfittingRow> Rows, List<ModuleNameRow> Names, List<WitnessBuild> Builds);

    private static readonly Witness Data = JsonSerializer.Deserialize<Witness>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Modules", "EliteDangerous", "Outfitting", "witness.json")), JsonSerializerOptions.Web)!;

    private static readonly OutfittingReference Reference = OutfittingReferenceReader.Read(Data.Rows, Data.Names);

    public static TheoryData<int> Builds => [.. Enumerable.Range(0, Data.Builds.Count)];

    [Theory]
    [MemberData(nameof(Builds))]
    public void Computes_the_same_ship_as_coriolis(int index)
    {
        var build = Data.Builds[index];
        var modules = build.Modules.Select(module => new BuildModule(module.Slot, module.Module,
            module.Blueprint is null && module.Special is null ? null : new BuildEngineering(module.Blueprint, module.Grade, module.Special, null))).ToList();

        var sheet = BuildSheet.Of(Reference.Ships[build.Ship], modules, Reference, new BlueprintIndex(Blueprints(build)));

        Assert.DoesNotContain(sheet.Problems, problem => problem.Contains("n'entre pas") || problem.Contains("inconnu"));
        var values = Values(sheet.Statistics);
        Assert.All(build.Expected, expected => Assert.InRange(
            values[expected.Key], expected.Value - Tolerance(expected.Value), expected.Value + Tolerance(expected.Value)));
    }

    [Fact]
    public void Engineering_measured_in_the_journal_wins_over_the_plan()
    {
        var ship = Reference.Ships["type9"];
        var drive = ship.Stock["FrameShiftDrive"];
        var mass = Reference.Modules[drive].Stat("mass");
        var measured = new BuildEngineering("Plan absent", 5, null, [new ModuleModifier("Mass", mass + 10, mass, true)]);

        var before = Sheet(ship, null).Statistics;
        var after = Sheet(ship, new BuildModule("FrameShiftDrive", drive, measured));

        Assert.Equal(before.Mass.Unladen + 10, after.Statistics.Mass.Unladen, 6);
        Assert.True(after.Statistics.Jump.Max < before.Jump.Max);
        Assert.Empty(after.Problems);
    }

    [Fact]
    public void Unknown_plan_is_reported()
    {
        var ship = Reference.Ships["type9"];
        var sheet = Sheet(ship, new BuildModule("FrameShiftDrive", ship.Stock["FrameShiftDrive"], new BuildEngineering("Plan absent", 5, null, null)));

        Assert.Contains(sheet.Problems, problem => problem.Contains("Plan absent"));
    }

    [Fact]
    public void Module_too_big_or_missing_is_reported()
    {
        var ship = Reference.Ships["type9"];
        var cargo = ship.Stock["Slot00_Size8"];

        Assert.Contains(Sheet(ship, new BuildModule("Slot12_Size1", cargo, null)).Problems, problem => problem.Contains("n'entre pas"));
        Assert.Contains(BuildSheet.Of(ship, [], Reference, new BlueprintIndex([])).Problems, problem => problem.Contains("PowerPlant"));
    }

    private static BuildSheet Sheet(ShipModel ship, BuildModule? change) =>
        BuildSheet.Of(ship, [.. ship.Stock.Where(entry => entry.Key != change?.Slot).Select(entry => new BuildModule(entry.Key, entry.Value, null)),
            .. change is null ? Array.Empty<BuildModule>() : [change]], Reference, new BlueprintIndex([]));

    private static double Tolerance(double value) => Math.Max(0.002, Math.Abs(value) * 0.002);

    // Le témoin désigne les plans par leur code du journal.
    private static List<Blueprint> Blueprints(WitnessBuild build) =>
        [.. from module in build.Modules
            from plan in new[] { (Code: module.Blueprint, Experimental: false), (Code: module.Special, Experimental: true) }
            where plan.Code is not null
            select new Blueprint(EngineeringTargets.Of(module.Module)!, plan.Code, plan.Experimental, [plan.Code.ToLowerInvariant()], [])];

    private static Dictionary<string, double> Values(ShipStatistics s) => new()
    {
        ["fullTankRange"] = s.Jump.FullTank, ["ladenRange"] = s.Jump.Laden, ["ladenFastestRange"] = s.Jump.RangeLaden,
        ["topSpeed"] = s.Motion.Speed, ["cargoCapacity"] = s.Mass.Cargo, ["fuelCapacity"] = s.Mass.Fuel,
        ["powerAvailable"] = s.Power.Available, ["powerRetracted"] = s.Power.Retracted, ["powerDeployed"] = s.Power.Deployed,
        ["shield"] = s.Shield.Strength, ["shieldKinRes"] = s.Shield.Resistances.Kinetic, ["shieldThermRes"] = s.Shield.Resistances.Thermal,
        ["shieldCells"] = s.Shield.Cells, ["armour"] = s.Hull.Armour, ["hullExplRes"] = s.Hull.Resistances.Explosive,
        ["modulearmour"] = s.Hull.ModuleArmour, ["moduleprotection"] = s.Hull.ModuleProtection,
        ["totalDps"] = s.Weapons.Damage, ["sdps"] = s.Weapons.SustainedDamage, ["totalEps"] = s.Weapons.Energy
    };
}
