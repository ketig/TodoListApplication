namespace TodoListApp.WebApi.Controllers;

using System.Diagnostics.CodeAnalysis;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Controller for managing tags and task-tag associations.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class TagsController : ControllerBase
{
    private const string Anonymous = "temp-user-id";
    private const string DatabaseErrorMessage = "A database error occurred.";
    private readonly ITagService tagService;
    private readonly ILogger<TagsController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TagsController"/> class.
    /// </summary>
    /// <param name="tagService">The tag service.</param>
    /// <param name="logger">The logger instance.</param>
    public TagsController(ITagService tagService, ILogger<TagsController> logger)
    {
        this.tagService = tagService ?? throw new ArgumentNullException(nameof(tagService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets all tags accessible to the current user.
    /// </summary>
    /// <returns>A list of tags with task counts.</returns>
    /// <response code="200">Returns the list of tags.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<TagDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<TagDto>>> GetAllTags()
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UsingAnonymousUser(this.logger);
            userId = Anonymous;
        }

        try
        {
            var tags = await this.tagService.GetAllTagsAsync(userId);
            Log.RetrievedTagsForUser(this.logger, tags.Count, userId);
            return this.Ok(tags);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorGettingTags(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationGettingTags(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while getting tags.");
        }
    }

    /// <summary>
    /// Gets all tasks that have a specific tag.
    /// </summary>
    /// <param name="tagId">The tag identifier.</param>
    /// <returns>A list of tasks with the specified tag.</returns>
    /// <response code="200">Returns the list of tasks.</response>
    /// <response code="400">If the tag ID is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpGet("{tagId}/tasks")]
    [ProducesResponseType(typeof(List<TaskWithTagsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<TaskWithTagsDto>>> GetTasksByTag(int tagId)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UsingAnonymousUser(this.logger);
            userId = Anonymous;
        }

        if (tagId <= 0)
        {
            Log.InvalidTagId(this.logger, tagId);
            return this.BadRequest("Tag ID must be greater than 0.");
        }

        try
        {
            var tasks = await this.tagService.GetTasksByTagAsync(tagId, userId);
            Log.RetrievedTasksForTag(this.logger, tasks.Count, tagId);
            return this.Ok(tasks);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorGettingTaskTags(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationGettingTaskTags(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while getting tasks.");
        }
    }

    /// <summary>
    /// Gets all tags associated with a specific task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <returns>A list of tags associated with the task.</returns>
    /// <response code="200">Returns the list of tags.</response>
    /// <response code="400">If the task ID is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user does not have access to the task.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpGet("tasks/{taskId}")]
    [ProducesResponseType(typeof(List<TagDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<List<TagDto>>> GetTaskTags(int taskId)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UsingAnonymousUser(this.logger);
            userId = Anonymous;
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return this.BadRequest("Task ID must be greater than 0.");
        }

        try
        {
            var tags = await this.tagService.GetTaskTagsAsync(taskId, userId);
            Log.RetrievedTagsForTask(this.logger, tags.Count, taskId);
            return this.Ok(tags);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserDoesNotHaveAccessToTask(this.logger, taskId, ex);
            return this.Forbid();
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorGettingTaskTags(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationGettingTaskTags(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while getting tags.");
        }
    }

    /// <summary>
    /// Adds a tag to a task. Creates the tag if it doesn't exist.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="request">The request containing the tag name.</param>
    /// <returns>The added tag.</returns>
    /// <response code="200">Returns the added tag.</response>
    /// <response code="400">If the request is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user does not have permission to modify the task.</response>
    /// <response code="404">If the task is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpPost("tasks/{taskId}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(TagDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TagDto>> AddTagToTask(int taskId, [FromBody] AddTagToTaskRequest request)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UsingAnonymousUser(this.logger);
            userId = Anonymous;
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return this.BadRequest("Task ID must be greater than 0.");
        }

        if (request == null || string.IsNullOrWhiteSpace(request.TagName))
        {
            Log.InvalidTagNameInRequest(this.logger);
            return this.BadRequest("Tag name is required.");
        }

        try
        {
            var tag = await this.tagService.AddTagToTaskAsync(taskId, request.TagName, userId);
            Log.AddedTagToTask(this.logger, request.TagName, taskId);
            return this.Ok(tag);
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserDoesNotHavePermissionToModifyTask(this.logger, taskId, ex);
            return this.Forbid();
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            Log.TaskNotFound(this.logger, taskId, ex);
            return this.NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorAddingTag(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationAddingTag(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while adding tag.");
        }
    }

    /// <summary>
    /// Removes a tag from a task.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagId">The tag identifier.</param>
    /// <returns>No content if successful.</returns>
    /// <response code="204">If the tag was successfully removed.</response>
    /// <response code="400">If the IDs are invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="403">If the user does not have permission to modify the task.</response>
    /// <response code="404">If the task or tag association is not found.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpDelete("tasks/{taskId}/tags/{tagId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> RemoveTagFromTask(int taskId, int tagId)
    {
        var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UsingAnonymousUser(this.logger);
            userId = Anonymous;
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskId(this.logger, taskId);
            return this.BadRequest("Task ID must be greater than 0.");
        }

        if (tagId <= 0)
        {
            Log.InvalidTagId(this.logger, tagId);
            return this.BadRequest("Tag ID must be greater than 0.");
        }

        try
        {
            var removed = await this.tagService.RemoveTagFromTaskAsync(taskId, tagId, userId);

            if (!removed)
            {
                Log.TagNotFoundOnTask(this.logger, tagId, taskId);
                return this.NotFound($"Tag {tagId} is not associated with task {taskId}.");
            }

            Log.RemovedTagFromTask(this.logger, tagId, taskId);
            return this.NoContent();
        }
        catch (UnauthorizedAccessException ex)
        {
            Log.UserDoesNotHavePermissionToModifyTask(this.logger, taskId, ex);
            return this.Forbid();
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("not found", StringComparison.OrdinalIgnoreCase))
        {
            Log.TaskNotFound(this.logger, taskId, ex);
            return this.NotFound(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgument(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorRemovingTag(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, DatabaseErrorMessage);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationRemovingTag(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while removing tag.");
        }
    }

    private static partial class Log
    {
        [LoggerMessage(
            EventId = 2001,
            Level = LogLevel.Warning,
            Message = "User ID not found in claims")]
        public static partial void UserIdNotFoundInClaims(ILogger logger);

        [LoggerMessage(
            EventId = 2002,
            Level = LogLevel.Warning,
            Message = "Invalid argument")]
        public static partial void InvalidArgument(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2003,
            Level = LogLevel.Warning,
            Message = "Invalid task ID: {taskId}")]
        public static partial void InvalidTaskId(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 2004,
            Level = LogLevel.Warning,
            Message = "Invalid tag ID: {tagId}")]
        public static partial void InvalidTagId(ILogger logger, int tagId);

        [LoggerMessage(
            EventId = 2010,
            Level = LogLevel.Information,
            Message = "Retrieved {count} tags for user {userId}")]
        public static partial void RetrievedTagsForUser(ILogger logger, int count, string userId);

        [LoggerMessage(
            EventId = 2011,
            Level = LogLevel.Error,
            Message = "Database error while getting tags")]
        public static partial void DatabaseErrorGettingTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2012,
            Level = LogLevel.Error,
            Message = "Invalid operation while getting tags")]
        public static partial void InvalidOperationGettingTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2020,
            Level = LogLevel.Information,
            Message = "Retrieved {count} tasks for tag {tagId}")]
        public static partial void RetrievedTasksForTag(ILogger logger, int count, int tagId);

        [LoggerMessage(
            EventId = 2021,
            Level = LogLevel.Error,
            Message = "Database error while getting tasks by tag")]
        public static partial void DatabaseErrorGettingTasksByTag(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2022,
            Level = LogLevel.Error,
            Message = "Invalid operation while getting tasks by tag")]
        public static partial void InvalidOperationGettingTasksByTag(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2030,
            Level = LogLevel.Information,
            Message = "Retrieved {count} tags for task {taskId}")]
        public static partial void RetrievedTagsForTask(ILogger logger, int count, int taskId);

        [LoggerMessage(
            EventId = 2031,
            Level = LogLevel.Warning,
            Message = "User does not have access to task {taskId}")]
        public static partial void UserDoesNotHaveAccessToTask(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 2032,
            Level = LogLevel.Error,
            Message = "Database error while getting task tags")]
        public static partial void DatabaseErrorGettingTaskTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2033,
            Level = LogLevel.Error,
            Message = "Invalid operation while getting task tags")]
        public static partial void InvalidOperationGettingTaskTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2040,
            Level = LogLevel.Warning,
            Message = "Invalid tag name in request")]
        public static partial void InvalidTagNameInRequest(ILogger logger);

        [LoggerMessage(
            EventId = 2041,
            Level = LogLevel.Information,
            Message = "Added tag '{tagName}' to task {taskId}")]
        public static partial void AddedTagToTask(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 2042,
            Level = LogLevel.Warning,
            Message = "User does not have permission to modify task {taskId}")]
        public static partial void UserDoesNotHavePermissionToModifyTask(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 2043,
            Level = LogLevel.Warning,
            Message = "Task {taskId} not found")]
        public static partial void TaskNotFound(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 2044,
            Level = LogLevel.Error,
            Message = "Database error while adding tag to task")]
        public static partial void DatabaseErrorAddingTag(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2045,
            Level = LogLevel.Error,
            Message = "Invalid operation while adding tag to task")]
        public static partial void InvalidOperationAddingTag(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2050,
            Level = LogLevel.Warning,
            Message = "Tag {tagId} not found on task {taskId}")]
        public static partial void TagNotFoundOnTask(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 2051,
            Level = LogLevel.Information,
            Message = "Removed tag {tagId} from task {taskId}")]
        public static partial void RemovedTagFromTask(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 2052,
            Level = LogLevel.Error,
            Message = "Database error while removing tag from task")]
        public static partial void DatabaseErrorRemovingTag(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2053,
            Level = LogLevel.Error,
            Message = "Invalid operation while removing tag from task")]
        public static partial void InvalidOperationRemovingTag(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 2060,
            Level = LogLevel.Warning,
            Message = "Using anonymous user for development - authentication not configured")]
        public static partial void UsingAnonymousUser(ILogger logger);
    }
}
