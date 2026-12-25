namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Distance maximale avec le tritium disponible. Jumps : sauts nécessaires, le dernier pouvant être plus court.
public sealed record CarrierRange(int DistanceLy, int Jumps)
{
    // HoldTritium : tritium en soute, remis au réservoir avant chaque saut ; il est déjà compté dans usedSpace.
    public static CarrierRange Of(int tank, int usedSpace, int holdTritium = 0)
    {
        tank = Math.Clamp(tank, 0, TritiumConsumption.TankCapacity);
        usedSpace = Math.Clamp(usedSpace, 0, TritiumConsumption.MaxCapacity);
        holdTritium = Math.Clamp(holdTritium, 0, usedSpace);

        for (var jumps = 0; ; jumps++)
        {
            var refill = Math.Min(TritiumConsumption.TankCapacity - tank, holdTritium);
            tank += refill;
            holdTritium -= refill;
            usedSpace -= refill;

            var needed = TritiumConsumption.For(TritiumConsumption.JumpRangeLy, usedSpace, tank);
            if (needed <= tank)
            {
                tank -= needed;
                continue;
            }

            var lastJump = (int)TritiumConsumption.DistanceFor(tank, usedSpace);
            return new CarrierRange(jumps * (int)TritiumConsumption.JumpRangeLy + lastJump, lastJump > 0 ? jumps + 1 : jumps);
        }
    }
}
