using System.ComponentModel.DataAnnotations;

namespace TaskApi.Models;

public enum TaskItemStatus
{
    Todo,
    InProgress,
    Done
}

public class Category
{
    public int Id { get; set; }
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    public ICollection<TaskItem> Tasks { get; set; } = new List<TaskItem>();
}

public class TaskItem
{
    public int Id { get; set; }
    [Required, MaxLength(200)]
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public TaskItemStatus Status { get; set; } = TaskItemStatus.Todo;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }
}

// DTOs
public record TaskDto(
    int Id,
    string Title,
    string? Description,
    string Status,
    int CategoryId,
    string CategoryName,
    DateTime CreatedAtUtc
);

public record CreateTaskRequest(
    [Required, MaxLength(200)] string Title,
    string? Description,
    TaskItemStatus Status,
    [Range(1, int.MaxValue)] int CategoryId
);

public record UpdateTaskRequest(
    [Required, MaxLength(200)] string Title,
    string? Description,
    TaskItemStatus Status,
    [Range(1, int.MaxValue)] int CategoryId
);

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize
);

public record LoginRequest(string Username, string Role);