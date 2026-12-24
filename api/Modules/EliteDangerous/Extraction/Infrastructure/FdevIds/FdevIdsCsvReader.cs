using System.Text.Json;
using Tools.Api.Modules.EliteDangerous.Extraction.Application.Data;

namespace Tools.Api.Modules.EliteDangerous.Extraction.Infrastructure.FdevIds;

// Lit les CSV d'EDCD/FDevIDs. Aucun champ n'y est entre guillemets : une ligne au nombre de colonnes inattendu arrête la lecture.
public static class FdevIdsCsvReader
{
    // id,symbol,rarity,type,category,name
    public static List<EliteItem> ReadMaterials(string csv) =>
        [.. Rows(csv, 6, "material.csv").Select(row => new EliteItem(
            Symbol(row[1]),
            row[3] switch
            {
                "Raw" => ItemFamily.RawMaterial,
                "Manufactured" => ItemFamily.ManufacturedMaterial,
                "Encoded" => ItemFamily.EncodedMaterial,
                _ => throw new FormatException($"material.csv : type inconnu {row[3]} ({row[1]}).")
            },
            row[5],
            Optional(row[4]),
            OptionalInt(row[2]),
            long.Parse(row[0]),
            []))];

    // id,symbol,category,name
    public static List<EliteItem> ReadCommodities(string csv) =>
        [.. Rows(csv, 4, "commodity.csv").Select(row =>
            new EliteItem(Symbol(row[1]), ItemFamily.Commodity, row[3], Optional(row[2]), null, long.Parse(row[0]), []))];

    // id,symbol,market_id,category,name
    public static List<EliteItem> ReadRareCommodities(string csv) =>
        [.. Rows(csv, 5, "rare_commodity.csv").Select(row =>
            new EliteItem(Symbol(row[1]), ItemFamily.RareCommodity, row[4], Optional(row[3]), null, long.Parse(row[0]), []))];

    // id,symbol,category,English name
    public static List<EliteItem> ReadMicroResources(string csv) =>
        [.. Rows(csv, 4, "microresources.csv").Select(row =>
            new EliteItem(Symbol(row[1]), ItemFamily.MicroResource, row[3], Optional(row[2]), null, long.Parse(row[0]), []))];

    // id,symbol,category,name,mount,guidance,ship,class,rating,entitlement
    public static List<EliteModule> ReadModules(string csv) =>
        [.. Rows(csv, 10, "outfitting.csv").Select(row => new EliteModule(
            long.Parse(row[0]),
            Symbol(row[1]),
            row[2],
            row[3],
            Optional(row[4]),
            Optional(row[5]),
            Optional(row[6]),
            OptionalInt(row[7]),
            Optional(row[8]),
            Optional(row[9])))];

    // id,system_address,market_id,name ; id = EngineerID du journal.
    public static List<EliteEngineer> ReadEngineers(string csv) =>
        [.. Rows(csv, 4, "engineers.csv").Select(row => new EliteEngineer(
            row[3].Trim(), long.Parse(row[0]), null, long.Parse(row[1]), long.Parse(row[2]),
            null, null, null, null, null, null, null, null, null, null, null))];

    // id,symbol,name,entitlement
    public static List<EliteOutfittingEntry> ReadShipyard(string csv) =>
        [.. Rows(csv, 4, "shipyard.csv").Select(row => new EliteOutfittingEntry(
            OutfittingKind.Shipyard,
            Symbol(row[1]),
            JsonSerializer.SerializeToElement(new { fdevId = long.Parse(row[0]), name = row[2], entitlement = Optional(row[3]) })))];

    // Le journal écrit les symboles en minuscules, FDevIDs avec des majuscules (« Iron », « SideWinder_Armour_Grade1 »).
    private static string Symbol(string value) => value.Trim().ToLowerInvariant();

    private static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int? OptionalInt(string value) => string.IsNullOrWhiteSpace(value) ? null : int.Parse(value);

    private static IEnumerable<string[]> Rows(string csv, int columns, string fileName)
    {
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var line in lines.Skip(1))
        {
            var row = line.Split(',');
            if (row.Length != columns || line.Contains('"'))
            {
                throw new FormatException($"{fileName} : ligne inattendue, {row.Length} colonnes au lieu de {columns} : {line}");
            }
            yield return row;
        }
    }
}
