namespace TodoListApp.WebApi.Models.DTOs;

using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;

/// <summary>
/// Request model for updating task status.
/// </summary>
[SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Used for JSON deserialization")]
[SuppressMessage("Performance", "CA1515:Consider making public types internal", Justification = "ASP.NET Core controllers must be public to be discovered by the framework and documented by Swagger/OpenAPI")]
public sealed class UpdateTaskStatusRequest
{
    /// <summary>
    /// Gets or sets the new status for the task.
    /// </summary>
    [Required(ErrorMessage = "Status is required.")]
    public string Status { get; set; } = string.Empty;
}
