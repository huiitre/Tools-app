using Tools.Api.Modules.EliteDangerous.Commanders.Domain;
using Tools.Api.Modules.EliteDangerous.Engineering.Domain;
using Xunit;

namespace Tools.Api.UnitTests.Modules.EliteDangerous;

public sealed class CommanderStateTests
{
    private static readonly DateTime Monday = new(2026, 12, 21, 18, 0, 0, DateTimeKind.Utc);

    private static readonly List<ShipModule> Fsd =
        [new("FrameShiftDrive", "int_hyperdrive_size5_class5", new(128673690, "FSD_LongRange", 5, 1, "Felicity Farseer", 300100, null, []))];

    private static CommanderState Empty() => new("F1", "Test", null, null, null, null, []);

    private static CommanderObservation Seen(
        MaterialStock? materials = null, List<CommanderShip>? ships = null, List<SoldShip>? sold = null) =>
        new(materials, null, null, null, ships ?? [], sold ?? []);

    [Fact]
    public void Un_releve_plus_ancien_n_ecrase_pas_le_plus_recent()
    {
        var state = Empty()
            .Observe(Seen(new MaterialStock([new("carbon", 60)], Monday.AddHours(1))))
            .Observe(Seen(new MaterialStock([new("carbon", 12)], Monday)));

        Assert.Equal(60, Assert.Single(state.Materials!.Items).Count);
    }

    [Fact]
    public void Un_hangar_plus_recent_garde_l_equipement_connu()
    {
        var state = Empty()
            .Observe(Seen(ships: [new CommanderShip(13, "explorer_nx", null, "HU-20E", Fsd, Monday)]))
            .Observe(Seen(ships: [new CommanderShip(13, "explorer_nx", "Caspian", null, null, Monday.AddHours(1))]));

        var ship = Assert.Single(state.Ships);
        Assert.Equal(("Caspian", "HU-20E"), (ship.Name, ship.Ident));
        Assert.Same(Fsd, ship.Modules);
    }

    [Fact]
    public void Un_vaisseau_vendu_disparait_sauf_s_il_a_ete_vu_depuis()
    {
        var state = Empty().Observe(Seen(ships:
        [
            new CommanderShip(6, "cobramkiii", null, null, null, Monday),
            new CommanderShip(8, "mandalay", null, null, null, Monday.AddHours(2))
        ]));

        state = state.Observe(Seen(sold: [new SoldShip(6, Monday.AddHours(1)), new SoldShip(8, Monday.AddHours(1))]));

        Assert.Equal([8], state.Ships.Select(ship => ship.ShipId));
    }
}
