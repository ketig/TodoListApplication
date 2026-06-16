namespace TodoListApp.WebApi.Controllers;

using Microsoft.AspNetCore.Mvc;

[Route("api/[controller]")]
[ApiController]
#pragma warning disable CA1515
public class BaseApiController : ControllerBase
#pragma warning restore CA1515
{
    /// <summary>
    /// Gets the current authenticated user's ID from JWT claims.
    /// </summary>
    /// <returns>The user ID, or null if not authenticated.</returns>
    protected string? GetCurrentUserId()
    {
        return this.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
    }

    /// <summary>
    /// Gets the current authenticated user's ID, or returns Unauthorized if not found.
    /// </summary>
    /// <returns>
    /// A tuple with (UserId, null) if successful, or (null, UnauthorizedResult) if not authenticated.
    /// </returns>
    protected (string? UserId, IActionResult? ErrorResult) GetCurrentUserIdOrUnauthorized()
    {
        var userId = this.GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return (null, this.Unauthorized(new { message = "User not authenticated" }));
        }

        return (userId, null);
    }

    /// <summary>
    /// Gets the current authenticated user's username from JWT claims.
    /// </summary>
    /// <returns>The username, or null if not authenticated.</returns>
    protected string? GetCurrentUserName()
    {
        return this.User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
    }

    /// <summary>
    /// Gets the current authenticated user's email from JWT claims.
    /// </summary>
    /// <returns>The email, or null if not authenticated.</returns>
    protected string? GetCurrentUserEmail()
    {
        return this.User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
    }

    /// <summary>
    /// Verifies that the current user has permission to access a resource owned by a specific user.
    /// </summary>
    /// <param name="resourceOwnerId">The ID of the user who owns the resource.</param>
    /// <returns>True if the current user owns the resource, false otherwise.</returns>
    protected bool CurrentUserOwnsResource(string resourceOwnerId)
    {
        var userId = this.GetCurrentUserId();
        return !string.IsNullOrEmpty(userId) && userId == resourceOwnerId;
    }

    /// <summary>
    /// Returns a Forbidden result if the current user doesn't own the specified resource.
    /// </summary>
    /// <param name="resourceOwnerId">The ID of the user who owns the resource.</param>
    /// <returns>
    /// A tuple with (true, null) if user owns resource, or (false, ForbidResult) if not.
    /// </returns>
    protected (bool IsAuthorized, IActionResult? ErrorResult) VerifyResourceOwnership(string resourceOwnerId)
    {
        if (!this.CurrentUserOwnsResource(resourceOwnerId))
        {
            return (false, this.Forbid());
        }

        return (true, null);
    }
}
