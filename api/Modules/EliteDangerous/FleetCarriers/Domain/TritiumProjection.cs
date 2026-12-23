namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

// Tritium à une étape de la route : ce que coûte le saut qui y mène et ce qui reste au réservoir en arrivant.
public sealed record TritiumAtStep(int Needed, int? Remaining, bool Sufficient);

public static class TritiumProjection
{
    // Une entrée par étape restante. Le réservoir est refait aux étapes de ravitaillement de Spansh ; une fois à sec,
    // la suite dépend de ce que le commandant remet, elle n'est plus chiffrée.
    public static List<TritiumAtStep> Along(CarrierRoute route, int tank, int usedSpace)
    {
        var result = new List<TritiumAtStep>();
        var dry = false;
        for (var index = route.CurrentIndex + 1; index < route.Steps.Count; index++)
        {
            var step = route.Steps[index];
            var needed = TritiumConsumption.For(step.DistanceLy, usedSpace, tank);
            var sufficient = !dry && needed <= tank;
            dry = !sufficient;
            tank = sufficient ? tank - needed : tank;
            result.Add(new TritiumAtStep(needed, sufficient ? tank : null, sufficient));

            if (!step.MustRestock) continue;
            tank = TritiumConsumption.TankCapacity;
            dry = false;
        }

        return result;
    }
}
