using System.Data;
using Dapper;

namespace Tools.Api.Modules.EliteDangerous.Common.Infrastructure;

// Ligne du commandant, commune aux sous-modules qui enregistrent ce qu'il envoie.
public static class CommanderTable
{
    // Le commandant est rattaché à l'utilisateur : un FID déjà vu garde sa ligne, seul son nom est remplacé.
    private const string UpsertSql = """
        INSERT INTO tools_elite_dangerous.commander (user_id, fid, name)
        VALUES (@UserId, @Fid, @Name)
        ON CONFLICT ON CONSTRAINT uq_elite_commander_user_fid
            DO UPDATE SET name = EXCLUDED.name, updated_at = now()
            WHERE tools_elite_dangerous.commander.name <> EXCLUDED.name
        RETURNING id
        """;

    private const string FindSql = """
        SELECT id FROM tools_elite_dangerous.commander WHERE user_id = @UserId AND fid = @Fid
        """;

    // Nom inchangé : l'upsert ne renvoie rien (aucune écriture inutile), la ligne existante est relue.
    public static async Task<long> Save(IDbConnection connection, IDbTransaction transaction, long userId, string fid, string name)
    {
        var parameters = new { UserId = userId, Fid = fid, Name = name };
        return await connection.ExecuteScalarAsync<long?>(new CommandDefinition(UpsertSql, parameters, transaction))
            ?? await connection.ExecuteScalarAsync<long>(new CommandDefinition(FindSql, parameters, transaction));
    }
}
