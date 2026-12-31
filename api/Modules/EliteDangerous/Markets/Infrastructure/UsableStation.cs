namespace Tools.Api.Modules.EliteDangerous.Markets.Infrastructure;

// Condition SQL sur la table station : le joueur peut s'y poser et y trouver ses services.
public static class UsableStation
{
    // Écarte les chantiers de colonisation, et les bases Odyssey où l'on se bat. La base en jeu est connue par les conflits
    // relevés ; sinon, toutes celles d'une faction en guerre sont écartées. Une guerre dure une semaine au plus : au-delà, on oublie.
    public const string Condition = """
        station.type IS DISTINCT FROM 'SpaceConstructionDepot' AND station.type IS DISTINCT FROM 'PlanetaryConstructionDepot'
        AND (station.type IS DISTINCT FROM 'OnFootSettlement' OR NOT COALESCE(
            (SELECT conflict.conflicts @> jsonb_build_array(jsonb_build_object('Type', 'war', 'Status', 'active', 'Stakes', jsonb_build_array(station.name)))
                    OR conflict.conflicts @> jsonb_build_array(jsonb_build_object('Type', 'civilwar', 'Status', 'active', 'Stakes', jsonb_build_array(station.name)))
             FROM tools_elite_dangerous.system_conflict AS conflict
             WHERE conflict.system_address = station.system_address AND conflict.observed_at > now() - INTERVAL '7 days'
               AND (station.details_at IS NULL OR conflict.observed_at >= station.details_at - INTERVAL '1 day')),
            station.faction_at_war AND station.details_at > now() - INTERVAL '7 days',
            FALSE))
        """;
}
