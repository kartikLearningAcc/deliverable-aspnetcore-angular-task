using Microsoft.EntityFrameworkCore;
using TaskApi.Data;
using TaskApi.Models;

namespace TaskApi.Services;

public interface ITaskService
{
    Task<PagedResult<TaskDto>> GetTasksAsync(TaskItemStatus? status, int page, int pageSize);
    Task<TaskDto?> GetByIdAsync(int id);
    Task<(TaskDto? Task, string? Error)> CreateAsync(CreateTaskRequest request);
    Task<(TaskDto? Task, string? Error, bool NotFound)> UpdateAsync(int id, UpdateTaskRequest request);
    Task<bool> DeleteAsync(int id);
    Task<IReadOnlyList<Category>> GetCategoriesAsync();
}

public class TaskService(AppDbContext db) : ITaskService
{
    public async Task<PagedResult<TaskDto>> GetTasksAsync(TaskItemStatus? status, int page, int pageSize)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.Tasks.AsNoTracking().Include(t => t.Category).AsQueryable();

        if (status.HasValue)
            query = query.Where(t => t.Status == status.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => ToDto(t))
            .ToListAsync();

        return new PagedResult<TaskDto>(items, total, page, pageSize);
    }

    public async Task<TaskDto?> GetByIdAsync(int id)
    {
        var task = await db.Tasks.AsNoTracking().Include(t => t.Category).FirstOrDefaultAsync(t => t.Id == id);
        return task is null ? null : ToDto(task);
    }

    public async Task<(TaskDto? Task, string? Error)> CreateAsync(CreateTaskRequest request)
    {
        var category = await db.Categories.FindAsync(request.CategoryId);
        if (category is null)
            return (null, $"Category with ID {request.CategoryId} does not exist.");

        var entity = new TaskItem
        {
            Title = request.Title.Trim(),
            Description = request.Description?.Trim(),
            Status = request.Status,
            CategoryId = request.CategoryId,
            Category = category
        };

        db.Tasks.Add(entity);
        await db.SaveChangesAsync();
        return (ToDto(entity), null);
    }

    public async Task<(TaskDto? Task, string? Error, bool NotFound)> UpdateAsync(int id, UpdateTaskRequest request)
    {
        var entity = await db.Tasks.Include(t => t.Category).FirstOrDefaultAsync(t => t.Id == id);
        if (entity is null)
            return (null, null, true);

        var category = await db.Categories.FindAsync(request.CategoryId);
        if (category is null)
            return (null, $"Category with ID {request.CategoryId} does not exist.", false);

        entity.Title = request.Title.Trim();
        entity.Description = request.Description?.Trim();
        entity.Status = request.Status;
        entity.CategoryId = request.CategoryId;
        entity.Category = category;

        await db.SaveChangesAsync();
        return (ToDto(entity), null, false);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var entity = await db.Tasks.FindAsync(id);
        if (entity is null) return false;

        db.Tasks.Remove(entity);
        await db.SaveChangesAsync();
        return true;
    }

    public async Task<IReadOnlyList<Category>> GetCategoriesAsync() =>
        await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

    private static TaskDto ToDto(TaskItem t) =>
        new(t.Id, t.Title, t.Description, t.Status.ToString(), t.CategoryId, t.Category?.Name ?? "Unknown", t.CreatedAtUtc);
}