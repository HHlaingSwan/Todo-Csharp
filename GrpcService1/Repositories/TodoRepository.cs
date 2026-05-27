using GrpcService1.Data;
using GrpcService1.Entities;
using Microsoft.EntityFrameworkCore;

namespace GrpcService1.Repositories;

public class TodoRepository(TodoDbContext db)
{
    public async Task<List<TodoEntity>> GetAllAsync()
    {
        return await db.Todos.ToListAsync();
    }

    public async Task<TodoEntity?> GetByIdAsync(int id)
    {
        return await db.Todos.FindAsync(id);
    }

    public async Task<TodoEntity> CreateAsync(string title)
    {
        var entity = new TodoEntity
        {
            Title = title,
            IsComplete = false
        };

        db.Todos.Add(entity);
        await db.SaveChangesAsync();

        return entity;
    }

    public async Task<TodoEntity> UpdateAsync(int id, string title, bool isComplete)
    {
        var entity = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo with ID {id} was not found.");

        entity.Title = title;
        entity.IsComplete = isComplete;
        await db.SaveChangesAsync();

        return entity;
    }

    public async Task DeleteAsync(int id)
    {
        var entity = await db.Todos.FindAsync(id)
            ?? throw new KeyNotFoundException($"Todo with ID {id} was not found.");

        db.Todos.Remove(entity);
        await db.SaveChangesAsync();
    }
}
