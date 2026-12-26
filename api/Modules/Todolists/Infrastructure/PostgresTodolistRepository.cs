using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Core.Security.Domain;
using Tools.Api.Modules.Todolists.Application.Ports;
using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.Modules.Todolists.Infrastructure;

// Lecture : connexion propre. Écriture : transaction ambiante de la session.
public sealed class PostgresTodolistRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : ITodolistRepository
{
    private const string SelectColumns = """
        SELECT id, name, is_active AS Active, is_favorite AS Favorite, color_hex AS ColorHex, display_order AS DisplayOrder, module_code AS ModuleCode
        FROM tools_todolist.todolist
        """;

    public async Task<List<Todolist>> FindAllByUserId(long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var rows = await connection.QueryAsync<TodolistRow>(new CommandDefinition(
            $"{SelectColumns} WHERE user_id = @UserId ORDER BY display_order, id",
            new { UserId = userId }));

        return rows.Select(ToDomain).ToList();
    }

    public async Task<Todolist?> FindByIdAndUserId(long todolistId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var row = await connection.QuerySingleOrDefaultAsync<TodolistRow>(new CommandDefinition(
            $"{SelectColumns} WHERE id = @TodolistId AND user_id = @UserId",
            new { TodolistId = todolistId, UserId = userId }));

        return row is null ? null : ToDomain(row);
    }

    public async Task<bool> ExistsForUser(long todolistId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        return await connection.ExecuteScalarAsync<bool>(new CommandDefinition(
            "SELECT EXISTS (SELECT 1 FROM tools_todolist.todolist WHERE id = @TodolistId AND user_id = @UserId)",
            new { TodolistId = todolistId, UserId = userId }));
    }

    public Task<long> Create(long userId, Todolist todolist) =>
        Connection().ExecuteScalarAsync<long>(new CommandDefinition(
            """
            INSERT INTO tools_todolist.todolist (user_id, name, is_active, is_favorite, color_hex, display_order, module_code)
            VALUES (@UserId, @Name, @Active, @Favorite, @ColorHex, @DisplayOrder, @ModuleCode)
            RETURNING id
            """,
            new
            {
                UserId = userId,
                todolist.Name,
                todolist.Active,
                todolist.Favorite,
                todolist.ColorHex,
                DisplayOrder = checked((int)todolist.DisplayOrder),
                ModuleCode = todolist.Module?.ToCode()
            },
            session.Transaction));

    public async Task<bool> Update(long userId, Todolist todolist) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_todolist.todolist
            SET name = @Name,
                is_active = @Active,
                is_favorite = @Favorite,
                color_hex = @ColorHex,
                display_order = @DisplayOrder,
                module_code = @ModuleCode,
                updated_at = now()
            WHERE id = @Id AND user_id = @UserId
            """,
            new
            {
                Id = todolist.Id,
                UserId = userId,
                todolist.Name,
                todolist.Active,
                todolist.Favorite,
                todolist.ColorHex,
                DisplayOrder = checked((int)todolist.DisplayOrder),
                ModuleCode = todolist.Module?.ToCode()
            },
            session.Transaction)) > 0;

    public async Task<bool> Delete(long todolistId, long userId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            "DELETE FROM tools_todolist.todolist WHERE id = @TodolistId AND user_id = @UserId",
            new { TodolistId = todolistId, UserId = userId },
            session.Transaction)) > 0;

    private static Todolist ToDomain(TodolistRow row) =>
        Todolist.Rehydrate(row.Id, row.Name, row.Active, row.Favorite, row.ColorHex, row.DisplayOrder, ModuleCodes.Parse(row.ModuleCode));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record TodolistRow(long Id, string Name, bool Active, bool Favorite, string ColorHex, int DisplayOrder, string? ModuleCode);
}
