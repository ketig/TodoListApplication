namespace TodoListApp.WebApp.Controllers;

using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Services;

/// <summary>
/// Controller for managing tags.
/// </summary>
#pragma warning disable CA1515
public sealed partial class TagsController : Controller
{
    private const string ActionName = "Details";
    private const string ErrorMessage = "ErrorMessage";
    private const string UnableToConnectToServerMessage = "Unable to connect to the server. Please try again later.";
    private readonly ITodoListWebApiService todoListService;
    private readonly ILogger<TagsController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TagsController"/> class.
    /// </summary>
    /// <param name="todoListService">The to-do list web API service.</param>
    /// <param name="logger">The logger.</param>
    public TagsController(
        ITodoListWebApiService todoListService,
        ILogger<TagsController> logger)
    {
        this.todoListService = todoListService ?? throw new ArgumentNullException(nameof(todoListService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Displays the list of all tags.
    /// </summary>
    /// <returns>The tags list view.</returns>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var tags = await this.todoListService.GetAllTagsAsync();

            var viewModel = new TagListViewModel
            {
                Tags = new Collection<TagWebApiModel>(tags),
                TotalCount = tags.Count,
            };

            Log.TagsListLoaded(this.logger, tags.Count);
            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingTags(this.logger, ex);
            this.TempData[ErrorMessage] = UnableToConnectToServerMessage;
            return this.RedirectToAction("Index", "Home");
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorLoadingTags(this.logger, ex);
            this.TempData[ErrorMessage] = "An error occurred while loading tags.";
            return this.RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorLoadingTags(this.logger, ex);
            throw;
        }
    }

    /// <summary>
    /// Displays tasks filtered by a specific tag.
    /// </summary>
    /// <param name="id">The tag identifier.</param>
    /// <returns>The tagged tasks view.</returns>
    [HttpGet]
    public async Task<IActionResult> Tasks(int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        if (id <= 0)
        {
            Log.InvalidTagId(this.logger, id);
            this.TempData[ErrorMessage] = "Invalid tag identifier.";
            return this.RedirectToAction(nameof(this.Index));
        }

        try
        {
            var allTags = await this.todoListService.GetAllTagsAsync();
            var tag = allTags.FirstOrDefault(t => t.Id == id);

            if (tag == null)
            {
                Log.TagNotFound(this.logger, id);
                this.TempData[ErrorMessage] = "Tag not found.";
                return this.RedirectToAction(nameof(this.Index));
            }

            var tasks = await this.todoListService.GetTasksByTagAsync(id);

            var viewModel = new TaggedTasksViewModel
            {
                Tag = tag,
                Tasks = new Collection<TodoTask>(tasks),
                TotalCount = tasks.Count,
            };

            Log.TaggedTasksLoaded(this.logger, id, tasks.Count);
            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingTaggedTasks(this.logger, id, ex);
            this.TempData[ErrorMessage] = UnableToConnectToServerMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorLoadingTaggedTasks(this.logger, id, ex);
            this.TempData[ErrorMessage] = "An error occurred while loading tasks for this tag.";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorLoadingTaggedTasks(this.logger, id, ex);
            throw;
        }
    }

    /// <summary>
    /// Adds a tag to a task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagName">The tag name.</param>
    /// <returns>Redirect to task details.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToTask(int todoListId, int taskId, string tagName)
    {
        // Validate model state
        if (!this.ModelState.IsValid)
        {
            this.TempData[ErrorMessage] = "Invalid request data.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }

        // Validate parameters
        if (todoListId <= 0 || taskId <= 0)
        {
            Log.InvalidIdsForAddTag(this.logger, todoListId, taskId);
            this.TempData[ErrorMessage] = "Invalid task or list identifier.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }

        if (string.IsNullOrWhiteSpace(tagName))
        {
            Log.EmptyTagName(this.logger);
            this.TempData[ErrorMessage] = "Tag name cannot be empty.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }

        try
        {
            var trimmedTagName = tagName.Trim();
            var tag = await this.todoListService.AddTagToTaskAsync(todoListId, taskId, trimmedTagName);

            if (tag == null)
            {
                Log.FailedToAddTag(this.logger, trimmedTagName, taskId);
                this.TempData[ErrorMessage] = "Failed to add tag to task.";
            }
            else
            {
                Log.TagAddedSuccessfully(this.logger, tag.Name, taskId);
                this.TempData["SuccessMessage"] = $"Tag '{tag.Name}' added successfully.";
            }

            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorAddingTag(this.logger, tagName, taskId, ex);
            this.TempData[ErrorMessage] = UnableToConnectToServerMessage;
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorAddingTag(this.logger, tagName, taskId, ex);
            this.TempData[ErrorMessage] = "An error occurred while adding the tag.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorAddingTag(this.logger, tagName, taskId, ex);
            throw;
        }
    }

    /// <summary>
    /// Removes a tag from a task.
    /// </summary>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="tagId">The tag identifier.</param>
    /// <returns>Redirect to task details.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveFromTask(int todoListId, int taskId, int tagId)
    {
        // Validate model state
        if (!this.ModelState.IsValid)
        {
            this.TempData[ErrorMessage] = "Invalid request data.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }

        // Validate parameters
        if (todoListId <= 0 || taskId <= 0 || tagId <= 0)
        {
            Log.InvalidIdsForRemoveTag(this.logger, todoListId, taskId, tagId);
            this.TempData[ErrorMessage] = "Invalid identifiers.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }

        try
        {
            var success = await this.todoListService.RemoveTagFromTaskAsync(todoListId, taskId, tagId);

            if (success)
            {
                Log.TagRemovedSuccessfully(this.logger, tagId, taskId);
                this.TempData["SuccessMessage"] = "Tag removed successfully.";
            }
            else
            {
                Log.FailedToRemoveTag(this.logger, tagId, taskId);
                this.TempData[ErrorMessage] = "Failed to remove tag from task.";
            }

            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorRemovingTag(this.logger, tagId, taskId, ex);
            this.TempData[ErrorMessage] = UnableToConnectToServerMessage;
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorRemovingTag(this.logger, tagId, taskId, ex);
            this.TempData[ErrorMessage] = "An error occurred while removing the tag.";
            return this.RedirectToAction(ActionName, "Task", new { id = taskId, todoListId });
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorRemovingTag(this.logger, tagId, taskId, ex);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 7001,
            Level = LogLevel.Information,
            Message = "Tags list loaded successfully. Count: {Count}")]
        public static partial void TagsListLoaded(ILogger logger, int count);

        [LoggerMessage(
            EventId = 7002,
            Level = LogLevel.Error,
            Message = "HTTP error loading tags list")]
        public static partial void HttpErrorLoadingTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 7003,
            Level = LogLevel.Error,
            Message = "Service error loading tags list")]
        public static partial void ServiceErrorLoadingTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 7004,
            Level = LogLevel.Error,
            Message = "Unexpected error loading tags list")]
        public static partial void UnexpectedErrorLoadingTags(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 7005,
            Level = LogLevel.Warning,
            Message = "Invalid tag ID provided: {TagId}")]
        public static partial void InvalidTagId(ILogger logger, int tagId);

        [LoggerMessage(
            EventId = 7006,
            Level = LogLevel.Warning,
            Message = "Tag not found: {TagId}")]
        public static partial void TagNotFound(ILogger logger, int tagId);

        [LoggerMessage(
            EventId = 7007,
            Level = LogLevel.Information,
            Message = "Tagged tasks loaded for tag {TagId}. Count: {Count}")]
        public static partial void TaggedTasksLoaded(ILogger logger, int tagId, int count);

        [LoggerMessage(
            EventId = 7008,
            Level = LogLevel.Error,
            Message = "HTTP error loading tasks for tag {TagId}")]
        public static partial void HttpErrorLoadingTaggedTasks(ILogger logger, int tagId, Exception ex);

        [LoggerMessage(
            EventId = 7009,
            Level = LogLevel.Error,
            Message = "Service error loading tasks for tag {TagId}")]
        public static partial void ServiceErrorLoadingTaggedTasks(ILogger logger, int tagId, Exception ex);

        [LoggerMessage(
            EventId = 7010,
            Level = LogLevel.Error,
            Message = "Unexpected error loading tasks for tag {TagId}")]
        public static partial void UnexpectedErrorLoadingTaggedTasks(ILogger logger, int tagId, Exception ex);

        [LoggerMessage(
            EventId = 7011,
            Level = LogLevel.Warning,
            Message = "Invalid IDs for adding tag. TodoListId: {TodoListId}, TaskId: {TaskId}")]
        public static partial void InvalidIdsForAddTag(ILogger logger, int todoListId, int taskId);

        [LoggerMessage(
            EventId = 7012,
            Level = LogLevel.Warning,
            Message = "Empty tag name provided")]
        public static partial void EmptyTagName(ILogger logger);

        [LoggerMessage(
            EventId = 7013,
            Level = LogLevel.Warning,
            Message = "Failed to add tag '{TagName}' to task {TaskId}")]
        public static partial void FailedToAddTag(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 7014,
            Level = LogLevel.Information,
            Message = "Tag '{TagName}' added successfully to task {TaskId}")]
        public static partial void TagAddedSuccessfully(ILogger logger, string tagName, int taskId);

        [LoggerMessage(
            EventId = 7015,
            Level = LogLevel.Error,
            Message = "HTTP error adding tag '{TagName}' to task {TaskId}")]
        public static partial void HttpErrorAddingTag(ILogger logger, string tagName, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7016,
            Level = LogLevel.Error,
            Message = "Service error adding tag '{TagName}' to task {TaskId}")]
        public static partial void ServiceErrorAddingTag(ILogger logger, string tagName, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7017,
            Level = LogLevel.Error,
            Message = "Unexpected error adding tag '{TagName}' to task {TaskId}")]
        public static partial void UnexpectedErrorAddingTag(ILogger logger, string tagName, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7018,
            Level = LogLevel.Warning,
            Message = "Invalid IDs for removing tag. TodoListId: {TodoListId}, TaskId: {TaskId}, TagId: {TagId}")]
        public static partial void InvalidIdsForRemoveTag(ILogger logger, int todoListId, int taskId, int tagId);

        [LoggerMessage(
            EventId = 7019,
            Level = LogLevel.Warning,
            Message = "Failed to remove tag {TagId} from task {TaskId}")]
        public static partial void FailedToRemoveTag(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 7020,
            Level = LogLevel.Information,
            Message = "Tag {TagId} removed successfully from task {TaskId}")]
        public static partial void TagRemovedSuccessfully(ILogger logger, int tagId, int taskId);

        [LoggerMessage(
            EventId = 7021,
            Level = LogLevel.Error,
            Message = "HTTP error removing tag {TagId} from task {TaskId}")]
        public static partial void HttpErrorRemovingTag(ILogger logger, int tagId, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7022,
            Level = LogLevel.Error,
            Message = "Service error removing tag {TagId} from task {TaskId}")]
        public static partial void ServiceErrorRemovingTag(ILogger logger, int tagId, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 7023,
            Level = LogLevel.Error,
            Message = "Unexpected error removing tag {TagId} from task {TaskId}")]
        public static partial void UnexpectedErrorRemovingTag(ILogger logger, int tagId, int taskId, Exception ex);
    }
}
