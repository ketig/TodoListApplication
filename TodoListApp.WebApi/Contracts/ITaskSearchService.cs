namespace TodoListApp.WebApi.Contracts;

using System.Diagnostics.CodeAnalysis;
using TodoListApp.WebApi.Models.DTOs;

/// <summary>
/// Defines methods for searching tasks across to-do lists.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public interface ITaskSearchService
{
    /// <summary>
    /// Searches for tasks based on the specified criteria.
    /// </summary>
    /// <param name="userId">The ID of the user performing the search.</param>
    /// <param name="criteria">The search criteria.</param>
    /// <returns>A task search result containing matching tasks and pagination information.</returns>
    Task<TaskSearchResult> SearchTasksAsync(string userId, TaskSearchCriteria criteria);
}
