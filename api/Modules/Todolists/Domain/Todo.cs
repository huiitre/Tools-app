using Tools.Api.Modules.Core.Common.Application.Exceptions;

namespace Tools.Api.Modules.Todolists.Domain;

public sealed class Todo
{
    public long? Id { get; }

    public long TodolistId { get; }

    public string Name
    {
        get;
        private set
        {
            if (string.IsNullOrWhiteSpace(value)) throw AppException.Validation("TODO_NAME_REQUIRED", "Le nom de la tâche est obligatoire");
            field = value;
        }
    }

    public string? Description { get; private set; }

    public bool Completed { get; private set; }

    public long DisplayOrder { get; private set; }

    public TodoPriority Priority { get; private set; }

    private Todo(
        long? id,
        long todolistId,
        string name,
        string? description,
        bool completed,
        long displayOrder,
        TodoPriority priority
    ) {
        Id = id;
        TodolistId = todolistId;
        Name = name;
        Description = description;
        Completed = completed;
        DisplayOrder = displayOrder;
        Priority = priority;
    }

    public static Todo Rehydrate(
        long id,
        long todolistId,
        string name,
        string? description,
        bool completed,
        long displayOrder,
        TodoPriority priority
    ) {
        return new Todo(id, todolistId, name, description, completed, displayOrder, priority);
    }

    // Une tâche naît toujours non terminée.
    public static Todo Create(
        long todolistId,
        string name,
        string? description,
        long? displayOrder,
        TodoPriority? priority
    ) {
        return new Todo(
            id: null,
            todolistId: todolistId,
            name: name,
            description: description,
            completed: false,
            displayOrder: displayOrder ?? 0,
            priority: priority ?? TodoPriority.NORMAL
        );
    }

    public void Update(
        string? name,
        string? description,
        bool? completed,
        long? displayOrder,
        TodoPriority? priority
    ) {
        if (name is not null) Name = name;
        if (description is not null) Description = description;
        if (completed.HasValue) Completed = completed.Value;
        if (displayOrder.HasValue) DisplayOrder = displayOrder.Value;
        if (priority.HasValue) Priority = priority.Value;
    }
}
