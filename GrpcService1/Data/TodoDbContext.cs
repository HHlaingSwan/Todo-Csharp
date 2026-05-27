using GrpcService1.Entities;
using Microsoft.EntityFrameworkCore;

namespace GrpcService1.Data;

public class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<TodoEntity> Todos => Set<TodoEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoEntity>(entity =>
        {
            entity.ToTable("Todos");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();

            entity.HasIndex(e => e.Title, "IX_Todos_Title");
            entity.HasIndex(e => e.IsComplete, "IX_Todos_IsComplete");
        });
    }
}
