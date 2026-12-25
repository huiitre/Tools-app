namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Tritium à une étape de la route : ce que coûte le saut qui y mène et ce qui reste au réservoir en arrivant.
// FromHold : à verser de la soute au réservoir avant ce saut, 0 s'il n'y a rien à faire.
public sealed record TritiumAtStep(int Needed, int? Remaining, bool Sufficient, int FromHold = 0);

public static class TritiumProjection
{
    // Une entrée par étape restante. Réservoir trop bas : il est refait avec le tritium de la soute, et aux étapes de
    // ravitaillement de Spansh ; une fois tout à sec, la suite dépend de ce que le commandant achète, elle n'est plus chiffrée.
    public static List<TritiumAtStep> Along(CarrierRoute route, int tank, int usedSpace, int holdTritium = 0)
    {
        var result = new List<TritiumAtStep>();
        var dry = false;
        var next = route.CurrentIndex + 1;
        for (var index = next; index < route.Steps.Count; index++)
        {
            var step = route.Steps[index];
            var needed = TritiumConsumption.For(step.DistanceLy, usedSpace, tank);
            var fromHold = 0;
            if (!dry && needed > tank && holdTritium > 0)
            {
                fromHold = Math.Min(TritiumConsumption.TankCapacity - tank, holdTritium);
                tank += fromHold;
                holdTritium -= fromHold;
                usedSpace -= fromHold;
                needed = TritiumConsumption.For(step.DistanceLy, usedSpace, tank);
            }

            var possible = !dry && needed <= tank;
            dry = !possible;
            tank = possible ? tank - needed : tank;
            // Prochain saut : le réservoir réel ne suffit pas tant que le commandant n'a pas fait le plein.
            var sufficient = possible && (index > next || fromHold == 0);
            result.Add(new TritiumAtStep(needed, sufficient ? tank : null, sufficient, fromHold));

            if (!step.MustRestock) continue;
            tank = TritiumConsumption.TankCapacity;
            dry = false;
        }

        return result;
    }
}
