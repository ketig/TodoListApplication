namespace TodoListApp.WebApi.Controllers;

using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TodoListApp.WebApi.Contracts;
using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Controller for searching tasks across to-do lists.
/// </summary>
[Route("api/[controller]")]
[ApiController]
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed partial class TaskSearchController : BaseApiController
{
    private readonly ITaskSearchService taskSearchService;
    private readonly ILogger<TaskSearchController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="TaskSearchController"/> class.
    /// </summary>
    /// <param name="taskSearchService">The task search service.</param>
    /// <param name="logger">The logger instance.</param>
    public TaskSearchController(ITaskSearchService taskSearchService, ILogger<TaskSearchController> logger)
    {
        this.taskSearchService = taskSearchService ?? throw new ArgumentNullException(nameof(taskSearchService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Searches for tasks based on the specified criteria.
    /// </summary>
    /// <param name="searchText">The text to search for in task titles.</param>
    /// <param name="createdFrom">The start date for task creation date filter.</param>
    /// <param name="createdTo">The end date for task creation date filter.</param>
    /// <param name="dueFrom">The start date for task due date filter.</param>
    /// <param name="dueTo">The end date for task due date filter.</param>
    /// <param name="pageNumber">The page number (default: 1).</param>
    /// <param name="pageSize">The page size (default: 20).</param>
    /// <returns>A task search result containing matching tasks.</returns>
    /// <response code="200">Returns the search results.</response>
    /// <response code="400">If the search criteria is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpGet("search")]
    [ProducesResponseType(typeof(TaskSearchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TaskSearchResult>> SearchTasks(
        [FromQuery] string? searchText = null,
        [FromQuery] DateTime? createdFrom = null,
        [FromQuery] DateTime? createdTo = null,
        [FromQuery] DateTime? dueFrom = null,
        [FromQuery] DateTime? dueTo = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20)
    {
        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return (ActionResult)error;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            return this.Unauthorized();
        }

        // Validate pagination parameters
        if (pageNumber < 1)
        {
            Log.InvalidPageNumber(this.logger, pageNumber);
            return this.BadRequest("Page number must be greater than 0.");
        }

        if (pageSize < 1 || pageSize > 100)
        {
            Log.InvalidPageSize(this.logger, pageSize);
            return this.BadRequest("Page size must be between 1 and 100.");
        }

        // Validate date ranges
        if (createdFrom.HasValue && createdTo.HasValue && createdFrom.Value > createdTo.Value)
        {
            Log.InvalidCreatedDateRange(this.logger, createdFrom, createdTo);
            return this.BadRequest("Created from date must be before created to date.");
        }

        if (dueFrom.HasValue && dueTo.HasValue && dueFrom.Value > dueTo.Value)
        {
            Log.InvalidDueDateRange(this.logger, dueFrom, dueTo);
            return this.BadRequest("Due from date must be before due to date.");
        }

        var criteria = new TaskSearchCriteria
        {
            SearchText = searchText,
            CreatedFrom = createdFrom,
            CreatedTo = createdTo,
            DueFrom = dueFrom,
            DueTo = dueTo,
            PageNumber = pageNumber,
            PageSize = pageSize,
        };

        try
        {
            var result = await this.taskSearchService.SearchTasksAsync(userId, criteria);

            Log.SearchCompleted(this.logger, userId, result.TotalCount);

            return this.Ok(result);
        }
        catch (ArgumentNullException ex)
        {
            Log.NullArgumentProvided(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidSearchCriteria(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationSearchingTasks(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while searching tasks.");
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorSearchingTasks(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "A database error occurred while searching tasks.");
        }
    }

    /// <summary>
    /// Searches for tasks based on POST request with search criteria in the body.
    /// </summary>
    /// <param name="criteria">The search criteria.</param>
    /// <returns>A task search result containing matching tasks.</returns>
    /// <response code="200">Returns the search results.</response>
    /// <response code="400">If the search criteria is invalid.</response>
    /// <response code="401">If the user is not authenticated.</response>
    /// <response code="500">If an internal server error occurs.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TaskSearchResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<TaskSearchResult>> SearchTasksPost([FromBody] TaskSearchCriteria criteria)
    {
        var (userId, error) = this.GetCurrentUserIdOrUnauthorized();
        if (error != null)
        {
            return (ActionResult)error;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            Log.UserIdNotFoundInClaims(this.logger);
            return this.Unauthorized();
        }

        if (criteria == null)
        {
            Log.SearchCriteriaIsNull(this.logger);
            return this.BadRequest("Search criteria cannot be null.");
        }

        // Validate pagination parameters
        if (criteria.PageNumber < 1)
        {
            Log.InvalidPageNumber(this.logger, criteria.PageNumber);
            return this.BadRequest("Page number must be greater than 0.");
        }

        if (criteria.PageSize < 1 || criteria.PageSize > 100)
        {
            Log.InvalidPageSize(this.logger, criteria.PageSize);
            return this.BadRequest("Page size must be between 1 and 100.");
        }

        // Validate date ranges
        if (criteria.CreatedFrom.HasValue && criteria.CreatedTo.HasValue && criteria.CreatedFrom.Value > criteria.CreatedTo.Value)
        {
            Log.InvalidCreatedDateRange(this.logger, criteria.CreatedFrom, criteria.CreatedTo);
            return this.BadRequest("Created from date must be before created to date.");
        }

        if (criteria.DueFrom.HasValue && criteria.DueTo.HasValue && criteria.DueFrom.Value > criteria.DueTo.Value)
        {
            Log.InvalidDueDateRange(this.logger, criteria.DueFrom, criteria.DueTo);
            return this.BadRequest("Due from date must be before due to date.");
        }

        try
        {
            var result = await this.taskSearchService.SearchTasksAsync(userId, criteria);

            Log.SearchCompleted(this.logger, userId, result.TotalCount);

            return this.Ok(result);
        }
        catch (ArgumentNullException ex)
        {
            Log.NullArgumentProvided(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            Log.InvalidSearchCriteria(this.logger, ex);
            return this.BadRequest(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            Log.InvalidOperationSearchingTasks(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "An error occurred while searching tasks.");
        }
        catch (DbUpdateException ex)
        {
            Log.DatabaseErrorSearchingTasks(this.logger, ex);
            return this.StatusCode(StatusCodes.Status500InternalServerError, "A database error occurred while searching tasks.");
        }
    }

    /// <summary>
    /// High-performance logging methods using LoggerMessage delegates.
    /// </summary>
    private static partial class Log
    {
        [LoggerMessage(
            EventId = 3001,
            Level = LogLevel.Warning,
            Message = "User ID not found in claims")]
        public static partial void UserIdNotFoundInClaims(ILogger logger);

        [LoggerMessage(
            EventId = 3002,
            Level = LogLevel.Warning,
            Message = "Invalid page number: {PageNumber}")]
        public static partial void InvalidPageNumber(
            ILogger logger,
            int pageNumber);

        [LoggerMessage(
            EventId = 3003,
            Level = LogLevel.Warning,
            Message = "Invalid page size: {PageSize}")]
        public static partial void InvalidPageSize(
            ILogger logger,
            int pageSize);

        [LoggerMessage(
            EventId = 3004,
            Level = LogLevel.Warning,
            Message = "Invalid created date range: from {From} to {To}")]
        public static partial void InvalidCreatedDateRange(
            ILogger logger,
            DateTime? from,
            DateTime? to);

        [LoggerMessage(
            EventId = 3005,
            Level = LogLevel.Warning,
            Message = "Invalid due date range: from {From} to {To}")]
        public static partial void InvalidDueDateRange(
            ILogger logger,
            DateTime? from,
            DateTime? to);

        [LoggerMessage(
            EventId = 3006,
            Level = LogLevel.Information,
            Message = "Search completed for user {UserId}: {TotalCount} tasks found")]
        public static partial void SearchCompleted(
            ILogger logger,
            string userId,
            int totalCount);

        [LoggerMessage(
            EventId = 3007,
            Level = LogLevel.Warning,
            Message = "Null argument provided")]
        public static partial void NullArgumentProvided(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 3008,
            Level = LogLevel.Warning,
            Message = "Invalid search criteria")]
        public static partial void InvalidSearchCriteria(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 3009,
            Level = LogLevel.Error,
            Message = "Invalid operation while searching tasks")]
        public static partial void InvalidOperationSearchingTasks(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 3010,
            Level = LogLevel.Error,
            Message = "Database error while searching tasks")]
        public static partial void DatabaseErrorSearchingTasks(
            ILogger logger,
            Exception ex);

        [LoggerMessage(
            EventId = 3011,
            Level = LogLevel.Warning,
            Message = "Search criteria is null")]
        public static partial void SearchCriteriaIsNull(ILogger logger);
    }
}
