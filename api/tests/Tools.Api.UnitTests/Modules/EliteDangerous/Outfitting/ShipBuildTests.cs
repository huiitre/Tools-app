using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Tools.Api.Modules.EliteDangerous.Outfitting.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous.Outfitting;

public sealed class ShipBuildTests
{
    private static ShipBuild Build(params BuildModule[] modules) => new(7, "F1", "Essai", "type9", null, [.. modules], default, default);

    [Fact]
    public void Only_the_improvements_still_to_do_go_to_the_wishlist()
    {
        var lines = Build(
            new("FrameShiftDrive", "int_hyperdrive_size6_class5", new("Increased FSD Range", 3, "Mass Manager", null)),
            new("PowerPlant", "int_powerplant_size6_class5", new("Overcharged", 5, null, [new ModuleModifier("Mass", 1, 1, true)])),
            new("MainEngines", "int_engine_size7_class5", null)).WishlistLines();

        var line = Assert.Single(lines);
        Assert.Equal(("FrameShiftDrive", "Increased FSD Range", "Mass Manager", 7L), (line.Slot, line.Blueprint, line.Experimental, line.BuildId!.Value));
        Assert.Equal([1, 2, 3, 0, 0], line.Rolls);
        Assert.Null(line.ShipId);
    }

    [Fact]
    public void Saving_touches_only_the_slots_whose_improvement_changed()
    {
        BuildModule Drive(int grade) => new("FrameShiftDrive", "int_hyperdrive_size6_class5", new("Increased FSD Range", grade, null, null));
        var kept = new BuildModule("LifeSupport", "int_lifesupport_size5_class2", new("Shielded", 2, null, null));
        var removed = new BuildModule("PowerPlant", "int_powerplant_size6_class5", new("Overcharged", 3, null, null));

        var (slots, lines) = Build(Drive(5), kept, removed with { Engineering = null }).WishlistChanges([Drive(3), kept, removed]);

        Assert.Equal(["FrameShiftDrive", "PowerPlant"], slots);
        Assert.Equal([1, 2, 3, 4, 5], Assert.Single(lines).Rolls);
        Assert.Empty(Build(kept).WishlistChanges([kept]).Slots);
    }

    [Fact]
    public void Experimental_alone_asks_for_no_grade()
    {
        var line = Assert.Single(Build(new BuildModule("FrameShiftDrive", "int_hyperdrive_size6_class5", new(null, 0, "Mass Manager", null))).WishlistLines());

        Assert.Equal([0, 0, 0, 0, 0], line.Rolls);
    }
}
