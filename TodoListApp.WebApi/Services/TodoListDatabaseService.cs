namespace TodoListApp.WebApi.Services;

using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service implementation for managing to-do lists in the database.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class TodoListDatabaseService : ITodoListDatabaseService
{
    private const string UserIdNotEmptyMessage = "User ID cannot be null or empty.";
    private readonly TodoListDbContext context;
    private readonly ILogger<TodoListDatabaseService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TodoListDatabaseService"/> class, providing access to the database
    /// context and logging functionality.
    /// </summary>
    /// <param name="context">The database context used to interact with the TodoList database. Cannot be <see langword="null"/>.</param>
    /// <param name="logger">The logger instance used for logging operations within the service. Cannot be <see langword="null"/>.</param>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="context"/> or <paramref name="logger"/> is <see langword="null"/>.</exception>
    public TodoListDatabaseService(TodoListDbContext context, ILogger<TodoListDatabaseService> logger)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc/>
    public Task<TodoList> CreateTodoListAsync(string title, string? description, string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdNotEmptyMessage, nameof(userId));
        }

        return this.CreateTodoListCoreAsync(title, description, userId);
    }

    /// <inheritdoc/>
    public Task<bool> DeleteTodoListAsync(int id, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdNotEmptyMessage, nameof(userId));
        }

        return this.DeleteTodoListCoreAsync(id, userId);
    }

    /// <inheritdoc/>
    public Task<TodoList?> GetTodoListByIdAsync(int id, string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdNotEmptyMessage, nameof(userId));
        }

        return this.GetTodoListByIdCoreAsync(id, userId);
    }

    /// <inheritdoc/>
    public Task<(List<TodoList> Lists, int TotalCount)> GetTodoListsAsync(string userId, int pageNumber = 1, int pageSize = 10)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdNotEmptyMessage, nameof(userId));
        }

        return this.GetTodoListsCoreAsync(userId, pageNumber, pageSize);
    }

    /// <inheritdoc/>
    public async Task<bool> HasAccessAsync(int listId, string userId)
    {
        return await this.context.TodoLists
            .AnyAsync(l => l.Id == listId && (l.OwnerId == userId));
    }

    /// <inheritdoc/>
    public Task<bool> UpdateTodoListAsync(int id, string title, string? description, string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Title cannot be null or empty.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(UserIdNotEmptyMessage, nameof(userId));
        }

        return this.UpdateTodoListCoreAsync(id, title, description, userId);
    }

    private async Task<bool> UpdateTodoListCoreAsync(int id, string title, string? description, string userId)
    {
        try
        {
            Log.UpdatingTodoList(this.logger, id, userId);

            var entity = await this.context.TodoLists
                .FirstOrDefaultAsync(l => l.Id == id && l.OwnerId == userId);

            if (entity == null)
            {
                Log.TodoListNotFoundOrNotOwner(this.logger, id, userId);
                return false;
            }

            entity.Title = title;
            entity.Description = description;
            entity.UpdatedAt = DateTime.UtcNow;

#pragma warning disable IDE0058
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.UpdatedTodoList(this.logger, id);
            return true;
        }
        catch (Exception ex)
        {
            Log.ErrorUpdatingTodoList(this.logger, id, ex);
            throw new InvalidOperationException("An error occurred while updating the to-do list.", ex);
        }
    }

    private async Task<bool> DeleteTodoListCoreAsync(int id, string userId)
    {
        try
        {
            Log.DeletingTodoList(this.logger, id, userId);

            var entity = await this.context.TodoLists
                .FirstOrDefaultAsync(l => l.Id == id && l.OwnerId == userId);

            if (entity == null)
            {
                Log.TodoListByIdNotFound(this.logger, id, userId);
                return false;
            }

#pragma warning disable IDE0058
            this.context.TodoLists.Remove(entity);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.DeletingTodoList(this.logger, id, userId);
            return true;
        }
        catch (Exception ex)
        {
            Log.ErrorDeletingTodoList(this.logger, id, ex);
            throw new InvalidOperationException("An error occurred while deleting the to-do list.", ex);
        }
    }

    private async Task<TodoList> CreateTodoListCoreAsync(string title, string? description, string userId)
    {
        try
        {
            Log.CreatingTodoList(this.logger, userId);

            var entity = new TodoListEntity
            {
                Title = title,
                Description = description,
                OwnerId = userId,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
            };

#pragma warning disable IDE0058
            this.context.Add(entity);
            await this.context.SaveChangesAsync();
#pragma warning restore IDE0058

            Log.CreatedTodoListSuccessfully(this.logger, entity.Id, userId);

            return new TodoList
            {
                Id = entity.Id,
                Title = entity.Title,
                Description = entity.Description,
                OwnerId = entity.OwnerId,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt ?? DateTime.UtcNow,
                TaskCount = 0,
            };
        }
        catch (Exception ex)
        {
            Log.ErrorCreatingTodoList(this.logger, userId, ex);
            throw new InvalidOperationException("An error occurred while creating the to-do list.", ex);
        }
    }

    private async Task<TodoList?> GetTodoListByIdCoreAsync(int id, string userId)
    {
        try
        {
            Log.FetchingTodoListById(this.logger, id, userId);

            var entity = await this.context.TodoLists
                .Where(l => l.Id == id && (l.OwnerId == userId))
                .Include(l => l.Tasks)
                .FirstOrDefaultAsync();

            if (entity == null)
            {
                Log.TodoListByIdNotFound(this.logger, id, userId);
                return null;
            }

            return new TodoList
            {
                Id = entity.Id,
                Title = entity.Title,
                Description = entity.Description,
                OwnerId = entity.OwnerId,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt ?? DateTime.UtcNow,
                TaskCount = entity.Tasks.Count,
            };
        }
        catch (Exception ex)
        {
            Log.ErrorFetchingTodoListById(this.logger, id, userId, ex);
            throw new InvalidOperationException("An error occurred while getting the to-do list by id.", ex);
        }
    }

    private async Task<(List<TodoList> Lists, int TotalCount)> GetTodoListsCoreAsync(string userId, int pageNumber = 1, int pageSize = 10)
    {
        try
        {
            Log.FetchingTodoLists(this.logger, userId, pageNumber, pageSize);

            var query = this.context.TodoLists!
                .Where(l => l.OwnerId == userId)
                .Include(l => l.Tasks);

            var totalCount = await query.CountAsync();
            var entities = await query
                .OrderByDescending(l => l.UpdatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var lists = entities.Select(e => new TodoList
            {
                Id = e.Id,
                Title = e.Title,
                Description = e.Description,
                OwnerId = e.OwnerId,
                CreatedAt = e.CreatedAt,
                UpdatedAt = e.UpdatedAt ?? DateTime.UtcNow,
                TaskCount = e.Tasks?.Count ?? 0,
            }).ToList();

            Log.FetchedTodoLists(this.logger, lists.Count, userId);

            return (lists, totalCount);
        }
        catch (Exception ex)
        {
            Log.ErrorFetchingTodoLists(this.logger, userId, ex);
            throw new InvalidOperationException("An error occurred while getting the to-do list.", ex);
        }
    }

    /// <summary>
    /// High-performance logging using LoggerMessage source generator.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 6001,
            Level = LogLevel.Information,
            Message = "Creating a new to-do list for user {userId}.")]
        public static partial void CreatingTodoList(ILogger logger, string userId);

        [LoggerMessage(
            EventId = 6002,
            Level = LogLevel.Information,
            Message = "Successfully created to-do list with ID {todoListId} for user {userId}.")]
        public static partial void CreatedTodoListSuccessfully(ILogger logger, int todoListId, string userId);

        [LoggerMessage(
            EventId = 6003,
            Level = LogLevel.Error,
            Message = "An error occurred while creating a to-do list for user {userId}.")]
        public static partial void ErrorCreatingTodoList(ILogger logger, string userId, Exception ex);

        [LoggerMessage(
            EventId = 6010,
            Level = LogLevel.Information,
            Message = "Deleting to-do list {listId} for user {userId}")]
        public static partial void DeletingTodoList(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 6011,
            Level = LogLevel.Warning,
            Message = "To-do list {listId} not found or user {userId} is not the owner")]
        public static partial void TodoListNotFoundOrNotOwner(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 6012,
            Level = LogLevel.Information,
            Message = "Deleted to-do list {listId}")]
        public static partial void DeletedTodoList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 6013,
            Level = LogLevel.Error,
            Message = "Error deleting to-do list {listId}")]
        public static partial void ErrorDeletingTodoList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 6020,
            Level = LogLevel.Information,
            Message = "Fetching to-do list with ID {todoListId} for user {userId}.")]
        public static partial void FetchingTodoListById(ILogger logger, int todoListId, string userId);

        [LoggerMessage(
            EventId = 6021,
            Level = LogLevel.Warning,
            Message = "To-do list with ID {todoListId} not found for user {userId}.")]
        public static partial void TodoListByIdNotFound(ILogger logger, int todoListId, string userId);

        [LoggerMessage(
            EventId = 6022,
            Level = LogLevel.Error,
            Message = "An error occurred while fetching to-do list with ID {todoListId} for user {userId}.")]
        public static partial void ErrorFetchingTodoListById(ILogger logger, int todoListId, string userId, Exception ex);

        [LoggerMessage(
            EventId = 6030,
            Level = LogLevel.Information,
            Message = "Fetching to-do lists for user {userId}, page {pageNumber} with size {pageSize}.")]
        public static partial void FetchingTodoLists(ILogger logger, string userId, int pageNumber, int pageSize);

        [LoggerMessage(
            EventId = 6031,
            Level = LogLevel.Information,
            Message = "Fetched {count} to-do lists for user {userId}.")]
        public static partial void FetchedTodoLists(ILogger logger, int count, string userId);

        [LoggerMessage(
            EventId = 6032,
            Level = LogLevel.Error,
            Message = "An error occurred while fetching to-do lists for user {userId}.")]
        public static partial void ErrorFetchingTodoLists(ILogger logger, string userId, Exception ex);

        [LoggerMessage(
            EventId = 6040,
            Level = LogLevel.Information,
            Message = "Updating to-do list {listId} for user {userId}")]
        public static partial void UpdatingTodoList(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 6041,
            Level = LogLevel.Warning,
            Message = "To-do list {listId} not found or user {userId} is not the owner")]
        public static partial void TodoListNotFoundOrNotOwnerForUpdate(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 6042,
            Level = LogLevel.Information,
            Message = "Updated to-do list {listId}")]
        public static partial void UpdatedTodoList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 6043,
            Level = LogLevel.Error,
            Message = "Error updating to-do list {listId}")]
        public static partial void ErrorUpdatingTodoList(ILogger logger, int listId, Exception ex);
    }
}
