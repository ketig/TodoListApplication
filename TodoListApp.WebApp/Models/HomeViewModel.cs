namespace TodoListApp.WebApp.Models;

/// <summary>
/// View model for the home page dashboard statistics.
/// </summary>
#pragma warning disable CA1515
public class HomeViewModel
#pragma warning restore CA1515
{
    /// <summary>
    /// Gets or sets the total number of to-do lists.
    /// </summary>
    public int TotalLists { get; set; }

    /// <summary>
    /// Gets or sets the number of pending tasks.
    /// </summary>
    public int PendingTasks { get; set; }

    /// <summary>
    /// Gets or sets the number of completed tasks.
    /// </summary>
    public int CompletedTasks { get; set; }

    /// <summary>
    /// Gets or sets the number of overdue tasks.
    /// </summary>
    public int OverdueTasks { get; set; }
}
