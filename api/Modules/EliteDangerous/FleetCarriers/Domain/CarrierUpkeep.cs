namespace Tools.Api.Modules.EliteDangerous.FleetCarriers.Domain;

public sealed record ServiceUpkeep(string Role, string Label, bool Suspended, long WeeklyCost);

// Entretien hebdomadaire, absent du journal : barème du jeu, par service.
// Vérifié le 23/12/2026 : 12,85 M affichés en jeu pour un carrier réel ; 34,95 M avec tous les services (Inara).
public static class CarrierUpkeep
{
    public const long CoreWeeklyCost = 5_000_000;

    private sealed record Tariff(string Label, long Active, long Suspended);

    private static readonly Dictionary<string, Tariff> Tariffs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Refuel"] = new("Ravitaillement", 1_500_000, 750_000),
        ["Repair"] = new("Réparation", 1_500_000, 750_000),
        ["Rearm"] = new("Armurerie", 1_500_000, 750_000),
        ["Exploration"] = new("Universal Cartographics", 1_850_000, 700_000),
        ["VistaGenomics"] = new("Vista Genomics", 1_500_000, 700_000),
        ["VoucherRedemption"] = new("Bureau des primes", 1_850_000, 850_000),
        ["BlackMarket"] = new("Entrepôt sécurisé", 2_000_000, 1_250_000),
        ["Bartender"] = new("Bar", 1_750_000, 1_250_000),
        ["PioneerSupplies"] = new("Pioneer Supplies", 5_000_000, 1_500_000),
        ["Outfitting"] = new("Équipement", 5_000_000, 1_500_000),
        ["Shipyard"] = new("Chantier naval", 6_500_000, 1_800_000),
        // Compris dans le coût de base.
        ["Captain"] = new("Commandement", 0, 0),
        ["Commodities"] = new("Marché", 0, 0),
        ["CarrierFuel"] = new("Dépôt de tritium", 0, 0),
    };

    // Services installés seulement ; un service inconnu (ajouté par une mise à jour du jeu) compte pour 0.
    public static List<ServiceUpkeep> PerService(IEnumerable<CarrierService> services) =>
        services.Where(service => service.Installed).Select(service =>
        {
            var tariff = Tariffs.GetValueOrDefault(service.Role) ?? new Tariff(service.Role, 0, 0);
            return new ServiceUpkeep(service.Role, tariff.Label, !service.Enabled, service.Enabled ? tariff.Active : tariff.Suspended);
        }).ToList();

    public static long Weekly(IEnumerable<CarrierService> services) =>
        CoreWeeklyCost + PerService(services).Sum(service => service.WeeklyCost);
}
