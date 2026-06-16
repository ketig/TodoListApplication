namespace TodoListApp.WebApp.Controllers;

using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Controller for managing tasks.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class TaskController : Controller
{
    private const string UnableToConnectToApiMessage = "Unable to connect to the API.";
    private const string ErrorMessageKey = "ErrorMessage";
    private const string ActionName = "Index";
    private const string ControllerName = "TodoList";
    private const string RequestTimedOutMessage = "Request timed out. Please try again.";
    private readonly ITodoListWebApiService apiService;
    private readonly ILogger<TaskController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskController"/> class.
    /// </summary>
    /// <param name="apiService">The API service.</param>
    /// <param name="logger">The logger.</param>
    public TaskController(ITodoListWebApiService apiService, ILogger<TaskController> logger)
    {
        this.apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Displays the list of tasks in a to-do list.
    /// Overdue tasks are marked with IsOverdue flag.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <returns>The index view with all tasks.</returns>
    [HttpGet]
    public async Task<IActionResult> Index(int todoListId)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(todoListId);
            if (list == null)
            {
                this.TempData[ErrorMessageKey] = "To-do list not found.";
                return this.RedirectToAction(ActionName, ControllerName);
            }

            var tasks = await this.apiService.GetTasksAsync(todoListId);

            var viewModels = tasks.Select(t => new TaskViewModel
            {
                Id = t.Id,
                TodoListId = t.TodoListId,
                TodoListTitle = list.Title,
                Title = t.Title,
                Description = t.Description,
                DueDate = t.DueDate,
                Status = t.Status,
                IsOverdue = t.IsOverdue, // US10
                CreatedDate = t.CreatedDate,
            }).ToList();

            this.ViewBag.TodoListId = todoListId;
            this.ViewBag.TodoListTitle = list.Title;

            return this.View(viewModels);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingTasks(this.logger, ex, todoListId);
            this.TempData[ErrorMessageKey] = UnableToConnectToApiMessage;
            return this.RedirectToAction(ActionName, ControllerName);
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingTasks(this.logger, ex, todoListId);
            this.TempData[ErrorMessageKey] = RequestTimedOutMessage;
            return this.RedirectToAction(ActionName, ControllerName);
        }
        catch
        {
            Log.UnexpectedErrorLoadingTasks(this.logger, todoListId);
            throw;
        }
    }

    /// <summary>
    /// Displays task details page.
    /// Shows if task is overdue.
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="id">The task ID.</param>
    /// <returns>The details view.</returns>
    [HttpGet]
    public async Task<IActionResult> Details(int todoListId, int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(todoListId);
            var task = await this.apiService.GetTaskByIdAsync(todoListId, id);

            if (list == null || task == null)
            {
                this.TempData[ErrorMessageKey] = "Task not found.";
                return this.RedirectToAction(nameof(this.Index), new { todoListId });
            }

            // Load tags for the task
            var tags = await this.apiService.GetTaskTagsAsync(todoListId, id);

            // Create view model with tags
            var viewModel = new TaskDetailsViewModel
            {
                Id = task.Id,
                Title = task.Title,
                Description = task.Description,
                CreatedDate = task.CreatedDate,
                DueDate = task.DueDate,
                Status = task.Status,
                TodoListId = todoListId,
                Tags = new Collection<TagWebApiModel>(tags),
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingTask(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = UnableToConnectToApiMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingTask(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = RequestTimedOutMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch
        {
            Log.UnexpectedErrorLoadingTask(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Displays the create task form (GET).
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <returns>The create view.</returns>
    [HttpGet]
    public async Task<IActionResult> Create(int todoListId)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(todoListId);
            if (list == null)
            {
                this.TempData[ErrorMessageKey] = "To-do list not found.";
                return this.RedirectToAction(ActionName, ControllerName);
            }

            var viewModel = new TaskViewModel
            {
                TodoListId = todoListId,
                TodoListTitle = list.Title,
                Status = "NotStarted",
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingCreateForm(this.logger, ex, todoListId);
            this.TempData[ErrorMessageKey] = UnableToConnectToApiMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingCreateForm(this.logger, ex);
            this.TempData[ErrorMessageKey] = RequestTimedOutMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch
        {
            Log.UnexpectedErrorLoadingCreateForm(this.logger, todoListId);
            throw;
        }
    }

    /// <summary>
    /// Creates a new task (POST).
    /// Task is automatically assigned to the creator.
    /// </summary>
    /// <param name="model">The form data.</param>
    /// <returns>Redirects to task list on success.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(TaskViewModel model)
    {
        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<IActionResult>(this.View(model));
        }

        ArgumentNullException.ThrowIfNull(model);

        return this.CreateCoreAsync(model);
    }

    /// <summary>
    /// Displays the edit task form (GET).
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="id">The task ID.</param>
    /// <returns>The edit view.</returns>
    [HttpGet]
    public async Task<IActionResult> Edit(int todoListId, int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(todoListId);
            var task = await this.apiService.GetTaskByIdAsync(todoListId, id);

            if (list == null || task == null)
            {
                this.TempData[ErrorMessageKey] = "Task not found.";
                return this.RedirectToAction(nameof(this.Index), new { todoListId });
            }

            var viewModel = new TaskViewModel
            {
                Id = task.Id,
                TodoListId = task.TodoListId,
                TodoListTitle = list.Title,
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Status = task.Status,
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingTask(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = UnableToConnectToApiMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingTask(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = RequestTimedOutMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch
        {
            Log.UnexpectedErrorLoadingTaskForEdit(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Updates an existing task (POST).
    /// </summary>
    /// <param name="id">The task ID.</param>
    /// <param name="model">The form data.</param>
    /// <returns>Redirects to task list on success.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(int id, TaskViewModel model)
    {
        ArgumentNullException.ThrowIfNull(model);

        if (id != model.Id)
        {
            return Task.FromResult<IActionResult>(this.NotFound());
        }

        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<IActionResult>(this.View(model));
        }

        return this.EditTaskCoreAsync(id, model);
    }

    /// <summary>
    /// Displays the delete confirmation (GET).
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="id">The task ID.</param>
    /// <returns>The delete confirmation view.</returns>
    [HttpGet]
    public async Task<IActionResult> Delete(int todoListId, int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(todoListId);
            var task = await this.apiService.GetTaskByIdAsync(todoListId, id);

            if (list == null || task == null)
            {
                this.TempData[ErrorMessageKey] = "Task not found.";
                return this.RedirectToAction(nameof(this.Index), new { todoListId });
            }

            var viewModel = new TaskViewModel
            {
                Id = task.Id,
                TodoListId = task.TodoListId,
                TodoListTitle = list.Title,
                Title = task.Title,
                Description = task.Description,
                DueDate = task.DueDate,
                Status = task.Status,
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingTaskForDelete(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = UnableToConnectToApiMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingTaskForDelete(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = RequestTimedOutMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch
        {
            Log.UnexpectedErrorLoadingTaskForDelete(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Deletes a task (POST).
    /// </summary>
    /// <param name="todoListId">The to-do list ID.</param>
    /// <param name="id">The task ID.</param>
    /// <returns>Redirects to task list.</returns>
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int todoListId, int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var success = await this.apiService.DeleteTaskAsync(todoListId, id);

            if (success)
            {
                this.TempData["SuccessMessage"] = "Task deleted successfully!";
            }
            else
            {
                this.TempData[ErrorMessageKey] = "Failed to delete task.";
            }

            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorDeletingTask(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = UnableToConnectToApiMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutDeletingTask(this.logger, ex, id);
            this.TempData[ErrorMessageKey] = RequestTimedOutMessage;
            return this.RedirectToAction(nameof(this.Index), new { todoListId });
        }
        catch
        {
            Log.UnexpectedErrorDeletingTask(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Gets comments for a task (AJAX).
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <returns>JSON array of comments.</returns>
    [HttpGet]
    public async Task<IActionResult> GetComments(int taskId)
    {
        if (!this.ModelState.IsValid)
        {
            return this.Json(new List<CommentWebApiModel>());
        }

        if (taskId <= 0)
        {
            Log.InvalidTaskIdForComments(this.logger, taskId);
            return this.Json(new List<CommentWebApiModel>());
        }

        try
        {
            Console.WriteLine($"=== GET COMMENTS: TaskId={taskId} ===");

            var comments = await this.apiService.GetTaskCommentsAsync(0, taskId);

            Console.WriteLine($"Got {comments.Count} comments from API");

            Log.CommentsLoadedSuccessfully(this.logger, comments.Count, taskId);
            return this.Json(comments);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingComments(this.logger, taskId, ex);
            return this.Json(new List<CommentWebApiModel>());
        }
        catch (InvalidOperationException ex)
        {
            Log.ServiceErrorLoadingComments(this.logger, taskId, ex);
            return this.Json(new List<CommentWebApiModel>());
        }
        catch (Exception ex)
        {
            Log.UnexpectedErrorLoadingComments(this.logger, taskId, ex);
            throw;
        }
    }

    private async Task<IActionResult> CreateCoreAsync(TaskViewModel model)
    {
        if (!this.ModelState.IsValid)
        {
            var list = await this.apiService.GetTodoListByIdAsync(model.TodoListId);
            if (list != null)
            {
                model.TodoListTitle = list.Title;
            }

            return this.View(model);
        }

        try
        {
#pragma warning disable IDE0058
            await this.apiService.CreateTaskAsync(
                model.TodoListId,
                model.Title,
                model.Description,
                model.DueDate);
#pragma warning restore IDE0058

            this.TempData["SuccessMessage"] = "Task created successfully!";
            return this.RedirectToAction(nameof(this.Index), new { todoListId = model.TodoListId });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorCreatingTask(this.logger, ex);
            this.ModelState.AddModelError(string.Empty, UnableToConnectToApiMessage);
            return this.View(model);
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutCreatingTask(this.logger, ex);
            this.ModelState.AddModelError(string.Empty, RequestTimedOutMessage);
            return this.View(model);
        }
        catch
        {
            Log.UnexpectedErrorCreatingTask(this.logger);
            throw;
        }
    }

    private async Task<IActionResult> EditTaskCoreAsync(int id, TaskViewModel model)
    {
        try
        {
            var success = await this.apiService.UpdateTaskAsync(
                model.TodoListId,
                id,
                model.Title,
                model.Description,
                model.DueDate,
                model.Status);

            if (!success)
            {
                this.TempData[ErrorMessageKey] = "Failed to update task. It may have been deleted.";
                return this.RedirectToAction(nameof(this.Index), new { todoListId = model.TodoListId });
            }

            this.TempData["SuccessMessage"] = "Task updated successfully!";
            return this.RedirectToAction(nameof(this.Index), new { todoListId = model.TodoListId });
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorUpdatingTask(this.logger, ex, id);
            this.ModelState.AddModelError(string.Empty, UnableToConnectToApiMessage);
            return this.View(model);
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutUpdatingTask(this.logger, ex, id);
            this.ModelState.AddModelError(string.Empty, RequestTimedOutMessage);
            return this.View(model);
        }
        catch
        {
            Log.UnexpectedErrorUpdatingTask(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 1001,
            Level = LogLevel.Error,
            Message = "HTTP error loading tasks for list {ListId}")]
        public static partial void HttpErrorLoadingTasks(
            ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 1002,
            Level = LogLevel.Error,
            Message = "Request timeout loading tasks for list {ListId}")]
        public static partial void TimeoutLoadingTasks(
            ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 1003,
            Level = LogLevel.Error,
            Message = "Unexpected error loading tasks for list {ListId}")]
        public static partial void UnexpectedErrorLoadingTasks(
            ILogger logger,
            int listId);

        [LoggerMessage(
            EventId = 1004,
            Level = LogLevel.Error,
            Message = "HTTP error loading task {TaskId}")]
        public static partial void HttpErrorLoadingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1005,
            Level = LogLevel.Error,
            Message = "Request timeout loading task {TaskId}")]
        public static partial void TimeoutLoadingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1006,
            Level = LogLevel.Error,
            Message = "Unexpected error loading task {TaskId}")]
        public static partial void UnexpectedErrorLoadingTask(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 1007,
            Level = LogLevel.Error,
            Message = "HTTP error loading create task form for list {ListId}")]
        public static partial void HttpErrorLoadingCreateForm(
            ILogger logger,
            Exception ex,
            int listId);

        [LoggerMessage(
            EventId = 1008,
            Level = LogLevel.Error,
            Message = "Request timeout loading create task form")]
        public static partial void TimeoutLoadingCreateForm(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 1009,
            Level = LogLevel.Error,
            Message = "Unexpected error loading create task form for list {ListId}")]
        public static partial void UnexpectedErrorLoadingCreateForm(
            ILogger logger,
            int listId);

        [LoggerMessage(
            EventId = 1010,
            Level = LogLevel.Error,
            Message = "HTTP error creating task")]
        public static partial void HttpErrorCreatingTask(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 1011,
            Level = LogLevel.Error,
            Message = "Request timeout creating task")]
        public static partial void TimeoutCreatingTask(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 1012,
            Level = LogLevel.Error,
            Message = "Unexpected error creating task")]
        public static partial void UnexpectedErrorCreatingTask(
            ILogger logger);

        [LoggerMessage(
            EventId = 1013,
            Level = LogLevel.Error,
            Message = "HTTP error loading task {TaskId} for editing")]
        public static partial void HttpErrorLoadingTaskForEdit(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1014,
            Level = LogLevel.Error,
            Message = "Request timeout loading task {TaskId} for editing")]
        public static partial void TimeoutLoadingTaskForEdit(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1015,
            Level = LogLevel.Error,
            Message = "Unexpected error loading task {TaskId} for editing")]
        public static partial void UnexpectedErrorLoadingTaskForEdit(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 1016,
            Level = LogLevel.Error,
            Message = "HTTP error updating task {TaskId}")]
        public static partial void HttpErrorUpdatingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1017,
            Level = LogLevel.Error,
            Message = "Request timeout updating task {TaskId}")]
        public static partial void TimeoutUpdatingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1018,
            Level = LogLevel.Error,
            Message = "Unexpected error updating task {TaskId}")]
        public static partial void UnexpectedErrorUpdatingTask(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 1019,
            Level = LogLevel.Error,
            Message = "HTTP error loading task {TaskId} for deletion")]
        public static partial void HttpErrorLoadingTaskForDelete(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1020,
            Level = LogLevel.Error,
            Message = "Request timeout loading task {TaskId} for deletion")]
        public static partial void TimeoutLoadingTaskForDelete(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1021,
            Level = LogLevel.Error,
            Message = "Unexpected error loading task {TaskId} for deletion")]
        public static partial void UnexpectedErrorLoadingTaskForDelete(
            ILogger logger,
            int taskId);

        [LoggerMessage(
            EventId = 1022,
            Level = LogLevel.Error,
            Message = "HTTP error deleting task {TaskId}")]
        public static partial void HttpErrorDeletingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1023,
            Level = LogLevel.Error,
            Message = "Request timeout deleting task {TaskId}")]
        public static partial void TimeoutDeletingTask(
            ILogger logger,
            Exception ex,
            int taskId);

        [LoggerMessage(
            EventId = 1024,
            Level = LogLevel.Error,
            Message = "Unexpected error deleting task {TaskId}")]
        public static partial void UnexpectedErrorDeletingTask(
            ILogger logger,
            int taskId);

        [LoggerMessage(
        EventId = 9001,
        Level = LogLevel.Warning,
        Message = "Invalid task ID {TaskId} for loading comments")]
        public static partial void InvalidTaskIdForComments(ILogger logger, int taskId);

        [LoggerMessage(
            EventId = 9002,
            Level = LogLevel.Information,
            Message = "Loaded {Count} comments for task {TaskId}")]
        public static partial void CommentsLoadedSuccessfully(ILogger logger, int count, int taskId);

        [LoggerMessage(
            EventId = 9003,
            Level = LogLevel.Error,
            Message = "HTTP error loading comments for task {TaskId}")]
        public static partial void HttpErrorLoadingComments(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 9004,
            Level = LogLevel.Error,
            Message = "Service error loading comments for task {TaskId}")]
        public static partial void ServiceErrorLoadingComments(ILogger logger, int taskId, Exception ex);

        [LoggerMessage(
            EventId = 9005,
            Level = LogLevel.Error,
            Message = "Unexpected error loading comments for task {TaskId}")]
        public static partial void UnexpectedErrorLoadingComments(ILogger logger, int taskId, Exception ex);
    }
}
