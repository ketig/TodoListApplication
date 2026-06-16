namespace TodoListApp.WebApi.Contracts;

using System.Diagnostics.CodeAnalysis;
using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Defines methods for managing tags and task-tag associations.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public interface ITagService
{
    /// <summary>
    /// Gets all tags accessible to the user with task counts.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>A list of tags with task counts.</returns>
    Task<List<TagDto>> GetAllTagsAsync(string? userId);

    /// <summary>
    /// Gets all tags associated with a specific task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>A list of tags associated with the task.</returns>
    Task<List<TagDto>> GetTaskTagsAsync(int taskId, string? userId);

    /// <summary>
    /// Gets all tasks that have a specific tag.
    /// </summary>
    /// <param name="tagId">The tag identifier.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>A list of tasks with the specified tag.</returns>
    Task<List<TaskWithTagsDto>> GetTasksByTagAsync(int tagId, string? userId);

    /// <summary>
    /// Adds a tag to a task. Creates the tag if it doesn't exist.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagName">The tag name.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>The added tag.</returns>
    Task<TagDto> AddTagToTaskAsync(int taskId, string tagName, string? userId);

    /// <summary>
    /// Removes a tag from a task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagId">The tag identifier.</param>
    /// <param name="userId">The user identifier (for access control).</param>
    /// <returns>True if the tag was removed, false otherwise.</returns>
    Task<bool> RemoveTagFromTaskAsync(int taskId, int tagId, string? userId);

    /// <summary>
    /// Checks if a user has access to a specific task (owner or editor).
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="userId">The user identifier.</param>
    /// <returns>True if the user has access, false otherwise.</returns>
    Task<bool> UserHasAccessToTaskAsync(int taskId, string? userId);
}
