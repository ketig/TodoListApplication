namespace TodoListApp.WebApp.Controllers;

using System.Collections.ObjectModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;

/// <summary>
/// Controller for handling task search functionality.
/// </summary>
#pragma warning disable CA1515
public partial class SearchController : Controller
{
    private readonly ITodoListWebApiService todoListWebApiService;
    private readonly ILogger<SearchController> logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="SearchController"/> class.
    /// </summary>
    /// <param name="taskService">The task web API service.</param>
    /// <param name="logger">The logger.</param>
    public SearchController(ITodoListWebApiService taskService, ILogger<SearchController> logger)
    {
        this.todoListWebApiService = taskService ?? throw new ArgumentNullException(nameof(taskService));
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Displays the task search page.
    /// </summary>
    /// <returns>The search view.</returns>
    [HttpGet]
    public IActionResult Index()
    {
        var viewModel = new TaskSearchResultViewModel();
        return this.View(viewModel);
    }

    /// <summary>
    /// Performs a task search based on the specified criteria.
    /// </summary>
    /// <param name="criteria">The search criteria.</param>
    /// <returns>The search results view.</returns>
    [HttpGet]
    public async Task<IActionResult> Results(TaskSearchCriteria criteria)
    {
        try
        {
            criteria ??= new TaskSearchCriteria();

            // Validate page number
            if (criteria.Page < 1)
            {
                criteria.Page = 1;
            }

            var (tasks, totalCount) = await this.todoListWebApiService.SearchTasksAsync(criteria);

            var viewModel = new TaskSearchResultViewModel
            {
                SearchCriteria = criteria,
                Tasks = new Collection<TaskSearchWebApiModel>(tasks),
                TotalCount = totalCount,
                CurrentPage = criteria.Page,
                TotalPages = (int)Math.Ceiling(totalCount / (double)criteria.PageSize),
            };

            Log.SearchCompleted(this.logger, totalCount);

            return this.View("Results", viewModel);
        }
        catch (HttpRequestException ex)
        {
            Log.ErrorPerformingTaskSearch(this.logger, ex);
            this.TempData["ErrorMessage"] = "An error occurred while communicating with the service. Please try again.";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (TimeoutException ex)
        {
            Log.ErrorPerformingTaskSearch(this.logger, ex);
            this.TempData["ErrorMessage"] = "The request timed out. Please try again.";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (InvalidOperationException ex)
        {
            Log.ErrorPerformingTaskSearch(this.logger, ex);
            this.TempData["ErrorMessage"] = "An error occurred while processing the request. Please try again.";
            return this.RedirectToAction(nameof(this.Index));
        }
        catch (Exception ex)
        {
            Log.ErrorPerformingTaskSearch(this.logger, ex);
            throw;
        }
    }

    /// <summary>
    /// Redirects to the task details page.
    /// </summary>
    /// <param name="taskId">The task identifier.</param>
    /// <param name="todoListId">The to-do list identifier.</param>
    /// <returns>Redirect to task details.</returns>
    [HttpGet]
    public IActionResult ViewTask(int taskId, int todoListId)
    {
        return this.RedirectToAction("Details", "Task", new { id = taskId, todoListId });
    }

    private static partial class Log
    {
        [LoggerMessage(
            EventId = 6001,
            Level = LogLevel.Error,
            Message = "Error performing task search")]
        public static partial void ErrorPerformingTaskSearch(ILogger logger, Exception ex);

        [LoggerMessage(
            EventId = 6002,
            Level = LogLevel.Information,
            Message = "Search completed. Found {Count} tasks matching criteria")]
        public static partial void SearchCompleted(ILogger logger, int count);
    }
}
