namespace TodoListApp.WebApi.Data;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Database context for user authentication and identity.
/// </summary>
#pragma warning disable CA1515
public class ApplicationDbContext : IdentityDbContext
#pragma warning restore CA1515
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationDbContext"/> class.
    /// </summary>
    /// <param name="options">The database context options.</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Configures the database schema.
    /// </summary>
    /// <param name="builder">The model builder.</param>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ArgumentNullException.ThrowIfNull(builder);

        // Customize table names if needed
#pragma warning disable IDE0058
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.ToTable("Users");
        });
#pragma warning restore IDE0058
    }
}
