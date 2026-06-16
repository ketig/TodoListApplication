namespace TodoListApp.WebApi.Controllers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Models;
using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Controller for managing to-do lists.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class TodoListsController : BaseApiController
{
    private readonly ITodoListDatabaseService todoListService;
    private readonly ILogger<TodoListsController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TodoListsController"/> class.
    /// </summary>
    /// <param name="todoListService">The to-do list service.</param>
    /// <param name="logger">The logger.</param>
    public TodoListsController(
        ITodoListDatabaseService todoListService,
        ILogger<TodoListsController> logger)
    {
        this.todoListService = todoListService ?? throw new ArgumentNullException(nameof(todoListService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Gets a paginated list of to-do lists for the current user.
    /// </summary>
    /// <param name="pageNumber">The page number (default: 1).</param>
    /// <param name="pageSize">The page size (default: 10, max: 100).</param>
    /// <returns>A paginated list of to-do lists in JSON format.</returns>
    /// <response code="200">Returns the list of to-do lists.</response>
    /// <response code="400">Invalid pagination parameters.</response>
    /// <response code="500">Internal server error.</response>
    [HttpGet]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<object>> GetTodoLists(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10)
    {
        var validationResult = this.ValidateGetTodoListsRequest(pageNumber, pageSize);
        if (validationResult.Error != null)
        {
            return validationResult.Error;
        }

        return await this.GetTodoListsCoreAsync(pageNumber, pageSize, validationResult.UserId);
    }

    /// <summary>
    /// Gets a specific to-do list by ID.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>The to-do list in JSON format.</returns>
    /// <response code="200">Returns the to-do list.</response>
    /// <response code="404">To-do list not found or user has no access.</response>
    /// <response code="500">Internal server error.</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(TodoListModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TodoListModel>> GetTodoList(int id)
    {
        var validationResult = this.ValidateAuthenticatedRequest();
        if (validationResult.Error != null)
        {
            return validationResult.Error;
        }

        return await this.GetTodoListCoreAsync(id, validationResult.UserId);
    }

    /// <summary>
    /// Creates a new to-do list.
    /// </summary>
    /// <param name="request">The to-do list data in JSON format.</param>
    /// <returns>The created to-do list.</returns>
    /// <response code="201">To-do list created successfully.</response>
    /// <response code="400">Invalid input data.</response>
    /// <response code="500">Internal server error.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TodoListModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TodoListModel>> CreateTodoList([FromBody] CreateTodoListRequest request)
    {
        var validationResult = this.ValidateCreateTodoListRequest(request);
        if (validationResult.Error != null)
        {
            return validationResult.Error;
        }

        return await this.CreateTodoListCoreAsync(request, validationResult.UserId);
    }

    /// <summary>
    /// Updates an existing to-do list.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <param name="request">The updated data in JSON format.</param>
    /// <returns>No content if successful.</returns>
    /// <response code="204">To-do list updated successfully.</response>
    /// <response code="400">Invalid input data.</response>
    /// <response code="404">To-do list not found or user is not the owner.</response>
    /// <response code="500">Internal server error.</response>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateTodoList(int id, [FromBody] UpdateTodoListRequest request)
    {
        var validationResult = this.ValidateUpdateTodoListRequest(request);
        if (validationResult.Error != null)
        {
            return validationResult.Error;
        }

        return await this.UpdateTodoListCoreAsync(id, request, validationResult.UserId);
    }

    /// <summary>
    /// Deletes a to-do list.
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <returns>No content if successful.</returns>
    /// <response code="204">To-do list deleted successfully.</response>
    /// <response code="404">To-do list not found or user is not the owner.</response>
    /// <response code="500">Internal server error.</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteTodoList(int id)
    {
        var validationResult = this.ValidateAuthenticatedRequest();
        if (validationResult.Error != null)
        {
            return validationResult.Error;
        }

        return await this.DeleteTodoListCoreAsync(id, validationResult.UserId);
    }

    private ValidationResult? ValidateTodoListRequestBody(object? request, string? title)
    {
        if (request == null)
        {
            return new ValidationResult { Error = this.BadRequest(new { error = "Request body is required." }) };
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            return new ValidationResult { Error = this.BadRequest(new { error = "Title is required." }) };
        }

        if (title.Length > 200)
        {
            return new ValidationResult { Error = this.BadRequest(new { error = "Title cannot exceed 200 characters." }) };
        }

        return null;
    }

    private ValidationResult ValidateAuthenticatedRequest()
    {
        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return new ValidationResult { Error = (ActionResult)error };
        }

        ArgumentNullException.ThrowIfNull(userId);

        return new ValidationResult { UserId = userId };
    }

    private ValidationResult ValidateCreateTodoListRequest(CreateTodoListRequest request) =>
    this.ValidateTodoListRequestBody(request, request?.Title) ?? this.ValidateAuthenticatedRequest();

    private ValidationResult ValidateUpdateTodoListRequest(UpdateTodoListRequest request) =>
        this.ValidateTodoListRequestBody(request, request?.Title) ?? this.ValidateAuthenticatedRequest();

    private async Task<IActionResult> UpdateTodoListCoreAsync(int id, UpdateTodoListRequest request, string userId)
    {
        try
        {
            var success = await this.todoListService.UpdateTodoListAsync(
                id,
                request.Title,
                request.Description,
                userId);

            if (!success)
            {
                Log.UpdateListFailed(this.logger, id, userId);
                return this.NotFound(new { error = $"To-do list with ID {id} not found or you don't have permission to update it." });
            }

            return this.NoContent();
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Log.ConcurrencyConflictUpdatingList(this.logger, id, ex);
            return this.Conflict(new { error = "The to-do list was modified by another user. Please refresh and try again." });
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorUpdatingList(this.logger, id, ex);
            return this.StatusCode(500, new { error = "A database error occurred while updating the to-do list." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentUpdatingList(this.logger, id, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            Log.UnexpectedErrorUpdatingList(this.logger, id);
            throw;
        }
    }

    private async Task<ActionResult<TodoListModel>> CreateTodoListCoreAsync(CreateTodoListRequest request, string userId)
    {
        try
        {
            var list = await this.todoListService.CreateTodoListAsync(
                request.Title,
                request.Description,
                userId);

            var model = new TodoListModel
            {
                Id = list.Id,
                Title = list.Title,
                Description = list.Description,
                OwnerId = list.OwnerId,
                CreatedAt = list.CreatedAt,
                UpdatedAt = list.UpdatedAt,
                TaskCount = list.TaskCount,
            };

            return this.CreatedAtAction(
                nameof(this.GetTodoList),
                new { id = model.Id },
                model);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorCreatingList(this.logger, ex);
            return this.StatusCode(500, new { error = "A database error occurred while creating the to-do list." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentCreatingList(this.logger, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            Log.UnexpectedErrorCreatingList(this.logger);
            throw;
        }
    }

    private async Task<ActionResult<TodoListModel>> GetTodoListCoreAsync(int id, string userId)
    {
        try
        {
            var list = await this.todoListService.GetTodoListByIdAsync(id, userId);

            if (list == null)
            {
                Log.ListNotFound(this.logger, id, userId);
                return this.NotFound(new { error = $"To-do list with ID {id} not found." });
            }

            var model = new TodoListModel
            {
                Id = list.Id,
                Title = list.Title,
                Description = list.Description,
                OwnerId = list.OwnerId,
                CreatedAt = list.CreatedAt,
                UpdatedAt = list.UpdatedAt,
                TaskCount = list.TaskCount,
            };

            return this.Ok(model);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorRetrievingList(this.logger, id, ex);
            return this.StatusCode(500, new { error = "A database error occurred while retrieving the to-do list." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentRetrievingList(this.logger, id, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            Log.UnexpectedErrorRetrievingList(this.logger, id);
            throw;
        }
    }

    private ValidationResult ValidateGetTodoListsRequest(int pageNumber, int pageSize)
    {
        if (pageNumber < 1)
        {
            Log.InvalidPageNumber(this.logger, pageNumber);
            return new ValidationResult { Error = this.BadRequest(new { error = "Page number must be greater than 0." }) };
        }

        if (pageSize < 1 || pageSize > 100)
        {
            Log.InvalidPageSize(this.logger, pageSize);
            return new ValidationResult { Error = this.BadRequest(new { error = "Page size must be between 1 and 100." }) };
        }

        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return new ValidationResult { Error = (ActionResult)error };
        }

        ArgumentNullException.ThrowIfNull(userId);

        return new ValidationResult { UserId = userId };
    }

    private async Task<ActionResult<object>> GetTodoListsCoreAsync(int pageNumber, int pageSize, string userId)
    {
        try
        {
            var (lists, totalCount) = await this.todoListService.GetTodoListsAsync(userId, pageNumber, pageSize);

            var models = lists.Select(l => new TodoListModel
            {
                Id = l.Id,
                Title = l.Title,
                Description = l.Description,
                OwnerId = l.OwnerId,
                CreatedAt = l.CreatedAt,
                UpdatedAt = l.UpdatedAt,
                TaskCount = l.TaskCount,
            }).ToList();

            var response = new
            {
                items = models,
                totalCount,
                pageNumber,
                pageSize,
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
                hasNextPage = pageNumber * pageSize < totalCount,
                hasPreviousPage = pageNumber > 1,
            };

            return this.Ok(response);
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorRetrievingLists(this.logger, ex);
            return this.StatusCode(500, new { error = "A database error occurred while retrieving to-do lists." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentRetrievingLists(this.logger, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch
        {
            Log.UnexpectedErrorRetrievingLists(this.logger);
            throw;
        }
    }

    private async Task<IActionResult> DeleteTodoListCoreAsync(int id, string userId)
    {
        try
        {
            var success = await this.todoListService.DeleteTodoListAsync(id, userId);

            if (!success)
            {
                Log.DeleteListFailed(this.logger, id, userId);
                return this.NotFound(new { error = $"To-do list with ID {id} not found or you don't have permission to delete it." });
            }

            return this.NoContent();
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorDeletingList(this.logger, id, ex);
            return this.StatusCode(500, new { error = "A database error occurred while deleting the to-do list." });
        }
        catch (ArgumentException ex)
        {
            Log.InvalidArgumentDeletingList(this.logger, id, ex);
            return this.BadRequest(new { error = ex.Message });
        }
        catch (Exception)
        {
            Log.UnexpectedErrorDeletingList(this.logger, id);
            throw;
        }
    }

    private static partial class Log
    {
        // GetTodoLists action logs
        [LoggerMessage(
            EventId = 1001,
            Level = LogLevel.Warning,
            Message = "Invalid page number: {PageNumber}")]
        public static partial void InvalidPageNumber(ILogger logger, int pageNumber);

        [LoggerMessage(
            EventId = 1002,
            Level = LogLevel.Warning,
            Message = "Invalid page size: {PageSize}")]
        public static partial void InvalidPageSize(ILogger logger, int pageSize);

        [LoggerMessage(
            EventId = 1003,
            Level = LogLevel.Error,
            Message = "Database error while retrieving to-do lists")]
        public static partial void DatabaseErrorRetrievingLists(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 1004,
            Level = LogLevel.Warning,
            Message = "Invalid argument while retrieving to-do lists")]
        public static partial void InvalidArgumentRetrievingLists(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 1005,
            Level = LogLevel.Error,
            Message = "Unexpected error retrieving to-do lists")]
        public static partial void UnexpectedErrorRetrievingLists(ILogger logger);

        [LoggerMessage(
            EventId = 1006,
            Level = LogLevel.Information,
            Message = "Retrieved {Count} to-do lists for user {UserId} (page {PageNumber}/{TotalPages})")]
        public static partial void ListsRetrievedSuccessfully(
             ILogger logger,
            int count,
            string userId,
            int pageNumber,
            int totalPages);

        // GetTodoList action logs
        [LoggerMessage(
            EventId = 2001,
            Level = LogLevel.Warning,
            Message = "To-do list {ListId} not found for user {UserId}")]
        public static partial void ListNotFound(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 2002,
            Level = LogLevel.Error,
            Message = "Database error while retrieving to-do list {ListId}")]
        public static partial void DatabaseErrorRetrievingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 2003,
            Level = LogLevel.Warning,
            Message = "Invalid argument while retrieving to-do list {ListId}")]
        public static partial void InvalidArgumentRetrievingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 2004,
            Level = LogLevel.Error,
            Message = "Unexpected error retrieving to-do list {ListId}")]
        public static partial void UnexpectedErrorRetrievingList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 2005,
            Level = LogLevel.Information,
            Message = "Retrieved to-do list {ListId} for user {UserId}")]
        public static partial void ListRetrievedSuccessfully(ILogger logger, int listId, string userId);

        // CreateTodoList action logs
        [LoggerMessage(
            EventId = 3001,
            Level = LogLevel.Error,
            Message = "Database error while creating to-do list")]
        public static partial void DatabaseErrorCreatingList(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 3002,
            Level = LogLevel.Warning,
            Message = "Invalid argument while creating to-do list")]
        public static partial void InvalidArgumentCreatingList(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 3003,
            Level = LogLevel.Error,
            Message = "Unexpected error creating to-do list")]
        public static partial void UnexpectedErrorCreatingList(ILogger logger);

        [LoggerMessage(
            EventId = 3004,
            Level = LogLevel.Information,
            Message = "Created to-do list {ListId} with title '{Title}' for user {UserId}")]
        public static partial void ListCreatedSuccessfully(ILogger logger, int listId, string title, string userId);

        [LoggerMessage(
            EventId = 3005,
            Level = LogLevel.Warning,
            Message = "Request body is null for CreateTodoList")]
        public static partial void CreateListRequestBodyNull(ILogger logger);

        [LoggerMessage(
            EventId = 3006,
            Level = LogLevel.Warning,
            Message = "Title validation failed: {ValidationError}")]
        public static partial void TitleValidationFailed(ILogger logger, string validationError);

        // UpdateTodoList action logs
        [LoggerMessage(
            EventId = 4001,
            Level = LogLevel.Warning,
            Message = "Failed to update to-do list {ListId} for user {UserId}")]
        public static partial void UpdateListFailed(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 4002,
            Level = LogLevel.Warning,
            Message = "Concurrency conflict while updating to-do list {ListId}")]
        public static partial void ConcurrencyConflictUpdatingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 4003,
            Level = LogLevel.Error,
            Message = "Database error while updating to-do list {ListId}")]
        public static partial void DatabaseErrorUpdatingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 4004,
            Level = LogLevel.Warning,
            Message = "Invalid argument while updating to-do list {ListId}")]
        public static partial void InvalidArgumentUpdatingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 4005,
            Level = LogLevel.Error,
            Message = "Unexpected error updating to-do list {ListId}")]
        public static partial void UnexpectedErrorUpdatingList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 4006,
            Level = LogLevel.Information,
            Message = "Updated to-do list {ListId} for user {UserId}")]
        public static partial void ListUpdatedSuccessfully(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 4007,
            Level = LogLevel.Warning,
            Message = "Request body is null for UpdateTodoList {ListId}")]
        public static partial void UpdateListRequestBodyNull(ILogger logger, int listId);

        // DeleteTodoList action logs
        [LoggerMessage(
            EventId = 5001,
            Level = LogLevel.Warning,
            Message = "Failed to delete to-do list {ListId} for user {UserId}")]
        public static partial void DeleteListFailed(ILogger logger, int listId, string userId);

        [LoggerMessage(
            EventId = 5002,
            Level = LogLevel.Error,
            Message = "Database error while deleting to-do list {ListId}")]
        public static partial void DatabaseErrorDeletingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5003,
            Level = LogLevel.Warning,
            Message = "Invalid argument while deleting to-do list {ListId}")]
        public static partial void InvalidArgumentDeletingList(ILogger logger, int listId, Exception ex);

        [LoggerMessage(
            EventId = 5004,
            Level = LogLevel.Error,
            Message = "Unexpected error deleting to-do list {ListId}")]
        public static partial void UnexpectedErrorDeletingList(ILogger logger, int listId);

        [LoggerMessage(
            EventId = 5005,
            Level = LogLevel.Information,
            Message = "Deleted to-do list {ListId} for user {UserId}")]
        public static partial void ListDeletedSuccessfully(ILogger logger, int listId, string userId);
    }

    private sealed class ValidationResult
    {
        public ActionResult? Error { get; init; }

        public string UserId { get; init; } = string.Empty;
    }
}
