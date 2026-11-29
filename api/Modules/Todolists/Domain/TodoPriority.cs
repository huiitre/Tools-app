using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Todolists.Domain;

// Noms identiques au type Postgres tools_todolist.todo_priority et au JSON.
public enum TodoPriority
{
    NORMAL,
    HAUT,
    URGENT
}

public static class TodoPriorities
{
    public static TodoPriority Parse(string value) =>
        Enum.TryParse<TodoPriority>(value, ignoreCase: true, out var priority) && Enum.IsDefined(priority)
            ? priority
            : throw AppException.Validation("TODO_PRIORITY_INVALID", "La priorité doit valoir NORMAL, HAUT ou URGENT");
}
