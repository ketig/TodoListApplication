namespace TodoListApp.WebApp.Controllers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Controller for managing to-do lists.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class TodoListController : Controller
{
    private const string ErrorMessage = "ErrorMessage";
    private const string ApiConnectionErrorMessage = "Unable to connect to the API. Please ensure the API is running.";
    private const string RequestTimeoutMessage = "Request timed out. Please try again.";
    private readonly ITodoListWebApiService apiService;
    private readonly ILogger<TodoListController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TodoListController"/> class.
    /// </summary>
    /// <param name="apiService">The API service.</param>
    /// <param name="logger">The logger.</param>
    public TodoListController(ITodoListWebApiService apiService, ILogger<TodoListController> logger)
    {
        this.apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Displays the list of all to-do lists.
    /// </summary>
    /// <returns>The index view.</returns>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        try
        {
            var lists = await this.apiService.GetTodoListsAsync();

            var viewModels = lists.Select(l => new TodoListViewModel
            {
                Id = l.Id,
                Title = l.Title,
                Description = l.Description,
                TaskCount = l.TaskCount,
                CreatedAt = l.CreatedAt,
                UpdatedAt = l.UpdatedAt,
            }).ToList();

            return this.View(viewModels);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingLists(this.logger, ex);
            this.TempData[ErrorMessage] = ApiConnectionErrorMessage;
            return this.View(new List<TodoListViewModel>());
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingLists(this.logger, ex);
            this.TempData[ErrorMessage] = RequestTimeoutMessage;
            return this.View(new List<TodoListViewModel>());
        }
        catch
        {
            Log.UnexpectedErrorLoadingLists(this.logger);
            throw;
        }
    }

    /// <summary>
    /// Displays details of a specific to-do list.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>The details view.</returns>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(id);

            if (list == null)
            {
                this.TempData[ErrorMessage] = "To-do list not found.";
                return this.RedirectToAction(nameof(this.Index));
            }

            var viewModel = new TodoListViewModel
            {
                Id = list.Id,
                Title = list.Title,
                Description = list.Description,
                TaskCount = list.TaskCount,
                CreatedAt = list.CreatedAt,
                UpdatedAt = list.UpdatedAt,
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingList(this.logger, id, ex);
            this.TempData[ErrorMessage] = ApiConnectionErrorMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingList(this.logger, id, ex);
            this.TempData[ErrorMessage] = RequestTimeoutMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch
        {
            Log.UnexpectedErrorLoadingList(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Displays the create form (GET).
    /// </summary>
    /// <returns>The create view.</returns>
    [HttpGet]
    public IActionResult Create()
    {
        return this.View(new TodoListViewModel());
    }

    /// <summary>
    /// Creates a new to-do list (POST).
    /// </summary>
    /// <param name="model">The form data.</param>
    /// <returns>Redirects to index on success.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Create(TodoListViewModel model)
    {
        if (!this.ModelState.IsValid)
        {
            return Task.FromResult<IActionResult>(this.View(model));
        }

        ArgumentNullException.ThrowIfNull(model);

        return this.CreateCoreAsync(model);
    }

    /// <summary>
    /// Displays the edit form (GET).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>The edit view.</returns>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(id);

            if (list == null)
            {
                this.TempData[ErrorMessage] = "To-do list not found.";
                return this.RedirectToAction(nameof(this.Index));
            }

            var viewModel = new TodoListViewModel
            {
                Id = list.Id,
                Title = list.Title,
                Description = list.Description,
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorLoadingListForEdit(this.logger, id, ex);
            this.TempData[ErrorMessage] = ApiConnectionErrorMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutLoadingListForEdit(this.logger, id, ex);
            this.TempData[ErrorMessage] = RequestTimeoutMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch
        {
            Log.UnexpectedErrorLoadingListForEdit(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Updates an existing to-do list (POST).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <param name="model">The form data.</param>
    /// <returns>Redirects to index on success.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Edit(int id, TodoListViewModel model)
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

        return this.EditCoreAsync(id, model);
    }

    /// <summary>
    /// Displays the delete confirmation (GET).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>The delete confirmation view.</returns>
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var list = await this.apiService.GetTodoListByIdAsync(id);

            if (list == null)
            {
                this.TempData[ErrorMessage] = "To-do list not found.";
                return this.RedirectToAction(nameof(this.Index));
            }

            var viewModel = new TodoListViewModel
            {
                Id = list.Id,
                Title = list.Title,
                Description = list.Description,
                TaskCount = list.TaskCount,
            };

            return this.View(viewModel);
        }
        catch (HttpRequestException)
        {
            Log.UnexpectedErrorLoadingLists(this.logger);
            this.TempData[ErrorMessage] = ApiConnectionErrorMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (TaskCanceledException)
        {
            Log.TimeoutLoadingListForDelete(this.logger, id);
            this.TempData[ErrorMessage] = RequestTimeoutMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch
        {
            Log.UnexpectedErrorLoadingListForDelete(this.logger, id);
            throw;
        }
    }

    /// <summary>
    /// Deletes a to-do list (POST).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>Redirects to index.</returns>
    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (!this.ModelState.IsValid)
        {
            return this.View();
        }

        try
        {
            var success = await this.apiService.DeleteTodoListAsync(id);

            if (success)
            {
                this.TempData["SuccessMessage"] = "To-do list deleted successfully!";
            }
            else
            {
                this.TempData[ErrorMessage] = "Failed to delete to-do list.";
            }

            return this.RedirectToAction(nameof(this.Index));
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorDeletingList(this.logger, id, ex);
            this.TempData[ErrorMessage] = ApiConnectionErrorMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutDeletingList(this.logger, id, ex);
            this.TempData[ErrorMessage] = RequestTimeoutMessage;
            return this.RedirectToAction(nameof(this.Index));
        }
        catch
        {
            Log.UnexpectedErrorDeletingList(this.logger, id);
            throw;
        }
    }

    private async Task<IActionResult> CreateCoreAsync(TodoListViewModel model)
    {
        try
        {
#pragma warning disable IDE0058
            await this.apiService.CreateTodoListAsync(model.Title, model.Description);
#pragma warning restore IDE0058

            this.TempData["SuccessMessage"] = "To-do list created successfully!";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorCreatingList(this.logger, ex);
            this.ModelState.AddModelError(string.Empty, ApiConnectionErrorMessage);
            return this.View(model);
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutCreatingList(this.logger, ex);
            this.ModelState.AddModelError(string.Empty, RequestTimeoutMessage);
            return this.View(model);
        }
        catch
        {
            Log.UnexpectedErrorCreatingList(this.logger);
            throw;
        }
    }

    private async Task<IActionResult> EditCoreAsync(int id, TodoListViewModel model)
    {
        try
        {
            var success = await this.apiService.UpdateTodoListAsync(id, model.Title, model.Description);

            if (!success)
            {
                this.TempData[ErrorMessage] = "Failed to update to-do list. It may have been deleted.";
                return this.RedirectToAction(nameof(this.Index));
            }

            this.TempData["SuccessMessage"] = "To-do list updated successfully!";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (HttpRequestException ex)
        {
            Log.HttpErrorUpdatingList(this.logger, id, ex);
            this.ModelState.AddModelError(string.Empty, ApiConnectionErrorMessage);
            return this.View(model);
        }
        catch (TaskCanceledException ex)
        {
            Log.TimeoutUpdatingList(this.logger, id, ex);
            this.ModelState.AddModelError(string.Empty, RequestTimeoutMessage);
            return this.View(model);
        }
        catch
        {
            Log.UnexpectedErrorUpdatingList(this.logger, id);
            throw;
        }
    }

    private static partial class Log
    {
        [LoggerMessage(
            EventId = 1001,
            Level = LogLevel.Error,
            Message = "HTTP error loading to-do lists")]
        public static partial void HttpErrorLoadingLists(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 1002,
            Level = LogLevel.Error,
            Message = "Request timeout loading to-do lists")]
        public static partial void TimeoutLoadingLists(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 1003,
            Level = LogLevel.Error,
            Message = "Unexpected error loading to-do lists")]
        public static partial void UnexpectedErrorLoadingLists(ILogger logger);

        [LoggerMessage(
            EventId = 2001,
            Level = LogLevel.Error,
            Message = "HTTP error loading to-do list {ListId}")]
        public static partial void HttpErrorLoadingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 2002,
            Level = LogLevel.Error,
            Message = "Request timeout loading to-do list {ListId}")]
        public static partial void TimeoutLoadingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 2003,
            Level = LogLevel.Error,
            Message = "Unexpected error loading to-do list {ListId}")]
        public static partial void UnexpectedErrorLoadingList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 3001,
            Level = LogLevel.Error,
            Message = "HTTP error creating to-do list")]
        public static partial void HttpErrorCreatingList(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 3002,
            Level = LogLevel.Error,
            Message = "Request timeout creating to-do list")]
        public static partial void TimeoutCreatingList(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 3003,
            Level = LogLevel.Error,
            Message = "Unexpected error creating to-do list")]
        public static partial void UnexpectedErrorCreatingList(ILogger logger);

        // Edit (GET) action logs
        [LoggerMessage(
            EventId = 4001,
            Level = LogLevel.Error,
            Message = "HTTP error loading to-do list {ListId} for editing")]
        public static partial void HttpErrorLoadingListForEdit(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 4002,
            Level = LogLevel.Error,
            Message = "Request timeout loading to-do list {ListId} for editing")]
        public static partial void TimeoutLoadingListForEdit(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 4003,
            Level = LogLevel.Error,
            Message = "Unexpected error loading to-do list {ListId} for editing")]
        public static partial void UnexpectedErrorLoadingListForEdit(ILogger logger, int listId);

        // Edit (POST) action logs
        [LoggerMessage(
            EventId = 5001,
            Level = LogLevel.Error,
            Message = "HTTP error updating to-do list {ListId}")]
        public static partial void HttpErrorUpdatingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5002,
            Level = LogLevel.Error,
            Message = "Request timeout updating to-do list {ListId}")]
        public static partial void TimeoutUpdatingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5003,
            Level = LogLevel.Error,
            Message = "Unexpected error updating to-do list {ListId}")]
        public static partial void UnexpectedErrorUpdatingList(ILogger logger, int listId);

        // Delete (GET) action logs
        [LoggerMessage(
            EventId = 6001,
            Level = LogLevel.Error,
            Message = "HTTP error loading to-do list {ListId} for deletion")]
        public static partial void HttpErrorLoadingListForDelete(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 6002,
            Level = LogLevel.Error,
            Message = "Request timeout loading to-do list {ListId} for deletion")]
        public static partial void TimeoutLoadingListForDelete(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 6003,
            Level = LogLevel.Error,
            Message = "Unexpected error loading to-do list {ListId} for deletion")]
        public static partial void UnexpectedErrorLoadingListForDelete(ILogger logger, int listId);

        // Delete (POST) action logs
        [LoggerMessage(
            EventId = 7001,
            Level = LogLevel.Error,
            Message = "HTTP error deleting to-do list {ListId}")]
        public static partial void HttpErrorDeletingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 7002,
            Level = LogLevel.Error,
            Message = "Request timeout deleting to-do list {ListId}")]
        public static partial void TimeoutDeletingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 7003,
            Level = LogLevel.Error,
            Message = "Unexpected error deleting to-do list {ListId}")]
        public static partial void UnexpectedErrorDeletingList(ILogger logger, int listId);

        // Optional: Success logs (Info level)
        [LoggerMessage(
            EventId = 8001,
            Level = LogLevel.Information,
            Message = "Successfully loaded {Count} to-do lists")]
        public static partial void ListsLoadedSuccessfully(ILogger logger, int count);

        [LoggerMessage(
            EventId = 8002,
            Level = LogLevel.Information,
            Message = "Successfully created to-do list with title '{Title}'")]
        public static partial void ListCreatedSuccessfully(ILogger logger, string title);

        [LoggerMessage(
            EventId = 8003,
            Level = LogLevel.Information,
            Message = "Successfully updated to-do list {ListId}")]
        public static partial void ListUpdatedSuccessfully(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 8004,
            Level = LogLevel.Information,
            Message = "Successfully deleted to-do list {ListId}")]
        public static partial void ListDeletedSuccessfully(ILogger logger, int listId);
    }
}
