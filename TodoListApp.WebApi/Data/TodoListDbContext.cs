namespace TodoListApp.WebApi.Data;

using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Models.Entities;

[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed class TodoListDbContext : DbContext
{
    public TodoListDbContext(DbContextOptions<TodoListDbContext> options)
        : base(options)
    {
    }

    private TodoListDbContext()
    {
    }

    public DbSet<TaskEntity> Tasks { get; set; } = null!;

    public DbSet<TodoListEntity> TodoLists { get; set; } = null!;

    public DbSet<TagEntity> Tags { get; set; } = null!;

    public DbSet<TaskTagEntity> TaskTags { get; set; } = null!;

    public DbSet<CommentEntity> Comments { get; set; } = null!;
}
