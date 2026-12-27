using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Health.Meals.Application.Ports;
using Tools.Api.Modules.Health.Meals.Domain;

namespace Tools.Api.Modules.Health.Meals.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresMealRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : IMealRepository
{
    private const string SelectColumns = """
        SELECT id, eaten_on AS EatenOn, moment, description
        FROM tools_health.meal
        """;

    public async Task<List<Meal>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var rows = await connection.QueryAsync<MealRow>(new CommandDefinition(
            $"""
            {SelectColumns}
            WHERE user_id = @UserId
            ORDER BY eaten_on DESC, array_position(ARRAY['MIDI', 'SOIR', 'AUTRE'], moment::text) DESC, id DESC
            """,
            new { UserId = userId }));

        return rows.Select(ToDomain).ToList();
    }

    public async Task<Meal?> FindByIdAndUserId(long mealId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var row = await connection.QuerySingleOrDefaultAsync<MealRow>(new CommandDefinition(
            $"{SelectColumns} WHERE id = @MealId AND user_id = @UserId",
            new { MealId = mealId, UserId = userId }));

        return row is null ? null : ToDomain(row);
    }

    public Task<long> Create(long userId, Meal meal) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_health.meal (user_id, eaten_on, moment, description)
            VALUES (@UserId, @EatenOn, @Moment, @Description)
            RETURNING id
            """,
            new { UserId = userId, meal.EatenOn, Moment = meal.Moment.ToString(), meal.Description },
            session.Transaction));

    public async Task<bool> Update(long userId, Meal meal) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_health.meal
            SET eaten_on = @EatenOn,
                moment = @Moment,
                description = @Description,
                updated_at = now()
            WHERE id = @Id AND user_id = @UserId
            """,
            new { meal.Id, UserId = userId, meal.EatenOn, Moment = meal.Moment.ToString(), meal.Description },
            session.Transaction)) > 0;

    public async Task<bool> Delete(long mealId, long userId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_health.meal WHERE id = @MealId AND user_id = @UserId",
            new { MealId = mealId, UserId = userId },
            session.Transaction)) > 0;

    private static Meal ToDomain(MealRow row) =>
        Meal.Rehydrate(row.Id, row.EatenOn, MealMoments.Parse(row.Moment), row.Description);

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record MealRow(long Id, DateOnly EatenOn, string Moment, string Description);
}
