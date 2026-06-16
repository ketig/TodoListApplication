namespace TodoListApp.WebApp.Contracts;

using System.Diagnostics.CodeAnalysis;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Services;

/// <summary>
/// Service interface for interacting with the TodoList Web API.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public interface ITodoListWebApiService
{
    // TodoList operations

    /// <summary>
    /// Gets all to-do lists.
    /// </summary>
    /// <returns>A list of to-do lists.</returns>
    Task<List<TodoList>> GetTodoListsAsync();

    /// <summary>
    /// Gets a specific to-do list by ID.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>The to-do list, or null if not found.</returns>
    Task<TodoList?> GetTodoListByIdAsync(int id);

    /// <summary>
    /// Creates a new to-do list.
    /// </summary>
    /// <param name="title">The list title.</param>
    /// <param name="description">The list description.</param>
    /// <returns>The created to-do list.</returns>
    Task<TodoList> CreateTodoListAsync(string title, string? description);

    /// <summary>
    /// Updates an existing to-do list.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <param name="title">The updated title.</param>
    /// <param name="description">The updated description.</param>
    /// <returns>True if successful.</returns>
    Task<bool> UpdateTodoListAsync(int id, string title, string? description);

    /// <summary>
    /// Deletes a to-do list.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>True if successful.</returns>
    Task<bool> DeleteTodoListAsync(int id);

    /// <summary>
    /// Gets all tasks in a to-do list.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <returns>A list of tasks.</returns>
    Task<List<TodoTask>> GetTasksAsync(int todoListId);

    /// <summary>
    /// Gets a specific task by ID.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="taskId">The task ID.</param>
    /// <returns>The task, or null if not found.</returns>
    Task<TodoTask?> GetTaskByIdAsync(int todoListId, int taskId);

    /// <summary>
    /// Creates a new task.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="title">The task title.</param>
    /// <param name="description">The task description.</param>
    /// <param name="dueDate">The task due date.</param>
    /// <returns>The created task.</returns>
    Task<TodoTask> CreateTaskAsync(int todoListId, string title, string? description, DateTime? dueDate);

    /// <summary>
    /// Updates an existing task.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="taskId">The task ID.</param>
    /// <param name="title">The updated title.</param>
    /// <param name="description">The updated description.</param>
    /// <param name="dueDate">The updated due date.</param>
    /// <param name="status">The updated status.</param>
    /// <returns>True if successful.</returns>
    Task<bool> UpdateTaskAsync(int todoListId, int taskId, string title, string? description, DateTime? dueDate, string status);

    /// <summary>
    /// Deletes a task.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="taskId">The task ID.</param>
    /// <returns>True if successful.</returns>
    Task<bool> DeleteTaskAsync(int todoListId, int taskId);

    /// <summary>
    /// Gets tasks assigned to the current user (US11).
    /// Supports filtering by status (US12) and sorting (US13).
    /// </summary>
    /// <param name="status">Status filter: NotStarted, InProgress, Completed, or null for active tasks.</param>
    /// <param name="sortBy">Sort field: title or duedate.</param>
    /// <param name="sortOrder">Sort order: asc or desc.</param>
    /// <returns>A list of assigned tasks.</returns>
    Task<List<TodoTask>> GetAssignedTasksAsync(string? status = null, string? sortBy = null, string sortOrder = "asc");

    /// <summary>
    /// Updates the status of a task (US14).
    /// </summary>
    /// <param name="taskId">The task ID.</param>
    /// <param name="newStatus">The new status.</param>
    /// <returns>The updated task.</returns>
    Task<TodoTask?> UpdateTaskStatusAsync(int taskId, string newStatus);

    /// <summary>
    /// Searches for tasks based on the specified criteria.
    /// </summary>
    /// <param name="criteria">The search criteria.</param>
    /// <returns>A task representing the asynchronous operation, containing the search results.</returns>
    Task<(List<TaskSearchWebApiModel> Tasks, int TotalCount)> SearchTasksAsync(TaskSearchCriteria criteria);

    /// <summary>
    /// Gets all tags.
    /// </summary>
    /// <returns>A list of all tags.</returns>
    Task<List<TagWebApiModel>> GetAllTagsAsync();

    /// <summary>
    /// Gets tags for a specific task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <returns>A list of tags for the task.</returns>
    Task<List<TagWebApiModel>> GetTaskTagsAsync(int todoListId, int taskId);

    /// <summary>
    /// Adds a tag to a task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagName">The tag name.</param>
    /// <returns>The created tag.</returns>
    Task<TagWebApiModel?> AddTagToTaskAsync(int todoListId, int taskId, string tagName);

    /// <summary>
    /// Removes a tag from a task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagId">The tag identifier.</param>
    /// <returns>True if successful, false otherwise.</returns>
    Task<bool> RemoveTagFromTaskAsync(int todoListId, int taskId, int tagId);

    /// <summary>
    /// Gets tasks by tag.
    /// </summary>
    /// <param name="tagId">The tag identifier.</param>
    /// <returns>A list of tasks with the specified tag.</returns>
    Task<List<TodoTask>> GetTasksByTagAsync(int tagId);

    /// <summary>
    /// Gets all comments for a specific task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <returns>A list of comments for the task.</returns>
    Task<List<CommentWebApiModel>> GetTaskCommentsAsync(int todoListId, int taskId);

    /// <summary>
    /// Creates a new comment on a task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="text">The comment text.</param>
    /// <returns>The created comment.</returns>
    Task<CommentWebApiModel?> CreateCommentAsync(int todoListId, int taskId, string text);

    /// <summary>
    /// Updates an existing comment.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="commentId">The comment identifier.</param>
    /// <param name="text">The updated comment text.</param>
    /// <returns>The updated comment.</returns>
    Task<CommentWebApiModel?> UpdateCommentAsync(int todoListId, int taskId, int commentId, string text);

    /// <summary>
    /// Deletes a comment.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="commentId">The comment identifier.</param>
    /// <returns>True if deleted successfully.</returns>
    Task<bool> DeleteCommentAsync(int todoListId, int taskId, int commentId);
}
