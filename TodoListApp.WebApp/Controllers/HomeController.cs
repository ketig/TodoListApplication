namespace TodoListApp.WebApp.Controllers;

using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Contracts;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Services;

/// <summary>
/// Controller for the home page and general application pages.
/// </summary>
#pragma warning disable CA1515
public partial class HomeController : Controller
#pragma warning restore CA1515
{
    private readonly ILogger<HomeController> logger;
    private readonly ITodoListWebApiService todoListService;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeController"/> class.
    /// </summary>
    /// <param name="logger">The logger instance.</param>
    /// <param name="todoListService">The to-do list web API service.</param>
    public HomeController(
        ILogger<HomeController> logger,
        ITodoListWebApiService todoListService)
    {
        this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
        this.todoListService = todoListService;
    }

    /// <summary>
    /// Displays the home page.
    /// </summary>
    /// <returns>The home page view.</returns>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var viewModel = new HomeViewModel();

        if (this.User.Identity?.IsAuthenticated == true && this.todoListService != null)
        {
            try
            {
                // Get user's statistics
                var lists = await this.todoListService.GetTodoListsAsync();
                var tasks = new List<TodoTask>();

                foreach (var list in lists)
                {
                    var listTasks = await this.todoListService.GetTasksAsync(list.Id);
                    tasks.AddRange(listTasks);
                }

                viewModel.TotalLists = lists.Count;
                viewModel.PendingTasks = tasks.Count(t => t.Status != "Completed");
                viewModel.CompletedTasks = tasks.Count(t => t.Status == "Completed");
                viewModel.OverdueTasks = tasks.Count(t => t.DueDate.HasValue &&
                                                          t.DueDate < DateTime.Now &&
                                                          t.Status != "Completed");

                Log.LoadedHomePageStatisticsForUser(
                    this.logger,
                    this.User.Identity.Name,
                    viewModel.TotalLists,
                    viewModel.PendingTasks);
            }
            catch (HttpRequestException ex)
            {
                // Network/API errors - log but continue with default values
                Log.HttpErrorLoadingHomePage(this.logger, ex, this.User.Identity.Name);
            }
            catch (InvalidOperationException ex)
            {
                // Configuration/service errors - log but continue
                Log.ServiceErrorLoadingHomePageStatistics(this.logger, ex, this.User.Identity.Name);
            }
            catch (Exception ex)
            {
                // Unexpected errors - log and rethrow
                Log.UnexpectedErrorLoadingHomePageStatistics(this.logger, ex, this.User.Identity.Name);
                throw;
            }
        }

        return this.View(viewModel);
    }

    /// <summary>
    /// Displays the privacy policy page.
    /// </summary>
    /// <returns>The privacy policy view.</returns>
    [HttpGet]
    public IActionResult Privacy()
    {
        return this.View();
    }

    /// <summary>
    /// Displays the error page.
    /// </summary>
    /// <returns>The error view.</returns>
    [HttpGet]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return this.View(new ErrorViewModel
        {
            RequestId = System.Diagnostics.Activity.Current?.Id ?? this.HttpContext.TraceIdentifier,
        });
    }

    private static partial class Log
    {
        [LoggerMessage(
            EventId = 8001,
            Level = LogLevel.Error,
            Message = "HTTP error loading home page statistics for user {UserName}")]
        public static partial void HttpErrorLoadingHomePage(
             ILogger logger,
             Exception ex,
            string? userName);

        [LoggerMessage(
            EventId = 8002,
            Level = LogLevel.Error,
            Message = "Service error loading home page statistics for user {UserName}")]
        public static partial void ServiceErrorLoadingHomePageStatistics(
             ILogger logger,
             Exception ex,
             string? userName);

        [LoggerMessage(
           EventId = 8003,
           Level = LogLevel.Error,
           Message = "Unexpected error loading home page statistics for user {UserName}")]
        public static partial void UnexpectedErrorLoadingHomePageStatistics(
            ILogger logger,
            Exception ex,
            string? userName);

        [LoggerMessage(
           EventId = 8004,
           Level = LogLevel.Information,
           Message = "Loaded home page statistics for user {UserName}: {TotalLists} lists, {PendingTasks} pending tasks")]
        public static partial void LoadedHomePageStatisticsForUser(
            ILogger logger,
            string? userName,
            int totalLists,
            int pendingTasks);
    }
}
