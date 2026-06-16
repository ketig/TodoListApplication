namespace TodoListApp.WebApi.Contracts;

using TodoListApp.WebApi.Services;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Service interface for managing to-do lists in the database.
/// </summary>
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public interface ITodoListDatabaseService
{
    /// <summary>
    /// Gets a paginated list of to-do lists for a specific user (US01).
    /// </summary>
    /// <param name="userId">The user ID.</param>
    /// <param name="pageNumber">The page number (1-based).</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>A list of to-do lists with pagination metadata.</returns>
    Task<(List<TodoList> Lists, int TotalCount)> GetTodoListsAsync(string userId, int pageNumber = 1, int pageSize = 10);

    /// <summary>
    /// Gets a specific to-do list by ID (US01).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <param name="userId">The user ID requesting the list.</param>
    /// <returns>The to-do list, or null if not found or unauthorized.</returns>
    Task<TodoList?> GetTodoListByIdAsync(int id, string userId);

    /// <summary>
    /// Creates a new to-do list (US02).
    /// </summary>
    /// <param name="title">The list title.</param>
    /// <param name="description">The list description.</param>
    /// <param name="userId">The user ID creating the list.</param>
    /// <returns>The created to-do list.</returns>
    Task<TodoList> CreateTodoListAsync(string title, string? description, string userId);

    /// <summary>
    /// Updates an existing to-do list (US04).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <param name="title">The updated title.</param>
    /// <param name="description">The updated description.</param>
    /// <param name="userId">The user ID requesting the update.</param>
    /// <returns>True if updated successfully, false otherwise.</returns>
    Task<bool> UpdateTodoListAsync(int id, string title, string? description, string userId);

    /// <summary>
    /// Deletes a to-do list (US03).
    /// </summary>
    /// <param name="id">The to-do list ID.</param>
    /// <param name="userId">The user ID requesting the deletion.</param>
    /// <returns>True if deleted successfully, false otherwise.</returns>
    Task<bool> DeleteTodoListAsync(int id, string userId);

    Task<bool> HasAccessAsync(int listId, string userId);
}
