using Dapper;
using Npgsql;
using Tools.Api.Modules.Core.Common.Infrastructure;
using Tools.Api.Modules.Todolists.Application.Ports;
using Tools.Api.Modules.Todolists.Domain;

namespace Tools.Api.Modules.Todolists.Infrastructure;

// priority est un enum Postgres : lu en texte, écrit avec un cast explicite.
public sealed class PostgresTodoRepository(
    NpgsqlDataSource dataSource,
    PostgresSession session) : ITodoRepository
{
    private const string SelectColumns = """
        SELECT t.id, t.todolist_id AS TodolistId, t.name, t.description, t.is_completed AS Completed,
               t.display_order AS DisplayOrder, t.priority::text AS Priority
        FROM tools_todolist.todo t
        JOIN tools_todolist.todolist l ON l.id = t.todolist_id
        """;

    public async Task<List<Todo>> FindAllByTodolistId(long todolistId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var rows = await connection.QueryAsync<TodoRow>(new CommandDefinition(
            $"{SelectColumns} WHERE l.id = @TodolistId AND l.user_id = @UserId ORDER BY t.display_order, t.id",
            new { TodolistId = todolistId, UserId = userId }));

        return rows.Select(ToDomain).ToList();
    }

    public async Task<Todo?> FindById(long todolistId, long todoId, long userId)
    {
        await using var connection = await dataSource.OpenConnectionAsync();

        var row = await connection.QuerySingleOrDefaultAsync<TodoRow>(new CommandDefinition(
            $"{SelectColumns} WHERE t.id = @TodoId AND l.id = @TodolistId AND l.user_id = @UserId",
            new { TodolistId = todolistId, TodoId = todoId, UserId = userId }));

        return row is null ? null : ToDomain(row);
    }

    // Le SELECT sur la todolist garantit en SQL que l'appelant en est propriétaire.
    public Task<long?> Create(long userId, Todo todo) =>
        Connection().ExecuteScalarAsync<long?>(new CommandDefinition(
            """
            INSERT INTO tools_todolist.todo (todolist_id, name, description, display_order, priority)
            SELECT id, @Name, @Description, @DisplayOrder, @Priority::tools_todolist.todo_priority
            FROM tools_todolist.todolist
            WHERE id = @TodolistId AND user_id = @UserId
            RETURNING id
            """,
            new
            {
                todo.TodolistId,
                UserId = userId,
                todo.Name,
                todo.Description,
                DisplayOrder = checked((int)todo.DisplayOrder),
                Priority = todo.Priority.ToString()
            },
            session.Transaction));

    public async Task<bool> Update(long userId, Todo todo) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            """
            UPDATE tools_todolist.todo t
            SET name = @Name,
                description = @Description,
                is_completed = @Completed,
                display_order = @DisplayOrder,
                priority = @Priority::tools_todolist.todo_priority,
                updated_at = now()
            FROM tools_todolist.todolist l
            WHERE t.id = @Id AND t.todolist_id = @TodolistId
              AND l.id = t.todolist_id AND l.user_id = @UserId
            """,
            new
            {
                Id = todo.Id,
                todo.TodolistId,
                UserId = userId,
                todo.Name,
                todo.Description,
                todo.Completed,
                DisplayOrder = checked((int)todo.DisplayOrder),
                Priority = todo.Priority.ToString()
            },
            session.Transaction)) > 0;

    public async Task<bool> Delete(long todolistId, long todoId, long userId) =>
        await Connection().ExecuteAsync(new CommandDefinition(
            """
            DELETE FROM tools_todolist.todo t
            USING tools_todolist.todolist l
            WHERE t.id = @TodoId AND t.todolist_id = @TodolistId
              AND l.id = t.todolist_id AND l.user_id = @UserId
            """,
            new { TodolistId = todolistId, TodoId = todoId, UserId = userId },
            session.Transaction)) > 0;

    private static Todo ToDomain(TodoRow row) => Todo.Rehydrate(
        row.Id,
        row.TodolistId,
        row.Name,
        row.Description,
        row.Completed,
        row.DisplayOrder,
        TodoPriorities.Parse(row.Priority));

    private NpgsqlConnection Connection() => session.Connection
        ?? throw new InvalidOperationException("Aucune transaction ouverte : cette écriture doit être encadrée.");

    private sealed record TodoRow(
        long Id,
        long TodolistId,
        string Name,
        string? Description,
        bool Completed,
        int DisplayOrder,
        string Priority);
}
