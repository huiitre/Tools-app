namespace Tools.Api.Modules.Dofus.Breeds.Domain;

public enum BreedSex
{
    Male,
    Female
}

public static class BreedSexes
{
    // asset_id Dofus 3 des classes affichées en homme : Enutrof, Sram, Iop, Sacrieur, Pandawa, Zobal, Ouginak, Forgelance.
    private static readonly HashSet<long> MaleBreedAssetIds = [3, 4, 8, 11, 12, 14, 18, 20];

    public static BreedSex DisplayedSexOf(long breedAssetId) =>
        MaleBreedAssetIds.Contains(breedAssetId) ? BreedSex.Male : BreedSex.Female;
}
