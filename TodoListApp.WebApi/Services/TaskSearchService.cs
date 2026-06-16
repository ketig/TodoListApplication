namespace TodoListApp.WebApi.Services;

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Data;
using TodoListApp.WebApi.Models;
using TodoListApp.WebApi.Models.DTOs;
using TodoListApp.WebApi.Models.Entities;

/// <summary>
/// Service for searching tasks across to-do lists.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
internal sealed partial class TaskSearchService : ITaskSearchService
{
    private readonly TodoListDbContext context;
    private readonly ILogger<TaskSearchService> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskSearchService"/> class.
    /// </summary>
    /// <param name="context">The database context.</param>
    /// <param name="logger">The logger instance.</param>
    public TaskSearchService(TodoListDbContext context, ILogger<TaskSearchService> logger)
    {
        this.context = context ?? throw new ArgumentNullException(nameof(context));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Searches for tasks based on the specified criteria.
    /// </summary>
    /// <param name="userId">The ID of the user performing the search.</param>
    /// <param name="criteria">The search criteria.</param>
    /// <returns>A task search result containing matching tasks and pagination information.</returns>
    public Task<TaskSearchResult> SearchTasksAsync(string userId, TaskSearchCriteria criteria)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User ID cannot be null or empty.", nameof(userId));
        }

        ArgumentNullException.ThrowIfNull(criteria);

        return this.SearchTasksCoreAsync(userId, criteria);
    }

    private async Task<TaskSearchResult> SearchTasksCoreAsync(string userId, TaskSearchCriteria criteria)
    {
        try
        {
            Log.SearchingTasks(this.logger, userId, criteria.SearchText, criteria.PageNumber, criteria.PageSize);

            var query = this.context.Tasks
                .Include(t => t.TodoList)
                .AsQueryable();

            query = query.Where(t => t.TodoList.OwnerId == userId);

            if (!string.IsNullOrWhiteSpace(criteria.SearchText))
            {
                query = query.Where(t => t.Title.Contains(criteria.SearchText));
            }

            if (criteria.CreatedFrom.HasValue)
            {
                query = query.Where(t => t.CreatedAt >= criteria.CreatedFrom.Value);
            }

            if (criteria.CreatedTo.HasValue)
            {
                var createdToEnd = criteria.CreatedTo.Value.Date.AddDays(1);
                query = query.Where(t => t.CreatedAt < createdToEnd);
            }

            if (criteria.DueFrom.HasValue)
            {
                query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value >= criteria.DueFrom.Value);
            }

            if (criteria.DueTo.HasValue)
            {
                var dueToEnd = criteria.DueTo.Value.Date.AddDays(1);
                query = query.Where(t => t.DueDate.HasValue && t.DueDate.Value < dueToEnd);
            }

            var totalCount = await query.CountAsync();

            var pageNumber = criteria.PageNumber > 0 ? criteria.PageNumber : 1;
            var pageSize = criteria.PageSize > 0 ? criteria.PageSize : 20;
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var tasks = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .Select(t => new TaskModel
                {
                    Id = t.Id,
                    Title = t.Title,
                    Description = t.Description,
                    DueDate = t.DueDate,
                    Status = t.Status.ToString(),
                    TodoListId = t.TodoListId,
                    AssigneeId = t.AssigneeId,
                    IsOverdue = t.DueDate.HasValue &&
                                t.DueDate.Value < DateTime.Now &&
                                t.Status != TaskStatus.Completed,
                })
                .ToListAsync();

            Log.FoundTasks(this.logger, totalCount, userId);

            return new TaskSearchResult
            {
                Tasks = new Collection<TaskModel>(tasks.ToList()),
                TotalCount = totalCount,
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalPages = totalPages,
            };
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorSearchingTasks(this.logger, ex, userId);
            throw;
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationSearchingTasks(this.logger, ex, userId);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 5001,
            Level = LogLevel.Information,
            Message = "Searching tasks for user {UserId} with criteria: SearchText={SearchText}, PageNumber={PageNumber}, PageSize={PageSize}")]
        public static partial void SearchingTasks(
            ILogger logger,
            string userId,
            string? searchText,
            int pageNumber,
            int pageSize);

        [LoggerMessage(
            EventId = 5002,
            Level = LogLevel.Information,
            Message = "Found {Count} tasks matching search criteria for user {UserId}")]
        public static partial void FoundTasks(
            ILogger logger,
            int count,
            string userId);

        [LoggerMessage(
            EventId = 5003,
            Level = LogLevel.Error,
            Message = "Database error while searching tasks for user {UserId}")]
        public static partial void DatabaseErrorSearchingTasks(
            ILogger logger,
            Exception ex,
            string userId);

        [LoggerMessage(
            EventId = 5004,
            Level = LogLevel.Error,
            Message = "Invalid operation while searching tasks for user {UserId}")]
        public static partial void InvalidOperationSearchingTasks(
            ILogger logger,
            Exception ex,
                string userId);
    }
}
