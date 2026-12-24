namespace Tools.Api.Modules.EliteDangerous.Engineering.Domain;

// Plans et expérimentaux connus, retrouvés par leur nom ou par leur code du journal.
public sealed class BlueprintIndex
{
    private readonly Dictionary<(string? Target, string Name, bool Experimental), Blueprint> byName = [];
    private readonly Dictionary<(string? Target, string Code, bool Experimental), Blueprint> byCode = [];

    public BlueprintIndex(IEnumerable<Blueprint> blueprints)
    {
        foreach (var blueprint in blueprints)
        {
            byName.TryAdd((blueprint.Target, blueprint.Name, blueprint.Experimental), blueprint);
            foreach (var code in blueprint.JournalCodes)
            {
                byCode.TryAdd((blueprint.Target, code, blueprint.Experimental), blueprint);
            }
        }
    }

    // target : type de plans du module, null s'il n'en a aucun.
    public Blueprint? Find(string? target, string? name, bool experimental) =>
        name is null ? null : byName.GetValueOrDefault((target, name, experimental));

    public Blueprint? FindByJournalCode(string? target, string? code, bool experimental) =>
        code is null ? null : byCode.GetValueOrDefault((target, code.ToLowerInvariant(), experimental));
}
