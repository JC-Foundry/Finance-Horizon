using System.Linq.Expressions;
using System.Reflection;
using FH.Data.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FH.Data.Extensions;

/// <summary>
/// <see cref="ModelBuilder"/> configuration for ownership scoping.
/// </summary>
public static class DataExtensions
{
    private static readonly PropertyInfo CurrentUserIdProperty =
        typeof(FinancialHorizonDbContext).GetProperty(nameof(FinancialHorizonDbContext.CurrentUserId))!;

    /// <summary>
    /// Installs global query filters scoping every <see cref="IOwnership"/> entity in the model to the
    /// context's current owner. Call this from <c>OnModelCreating</c>, last.
    /// </summary>
    /// <param name="modelBuilder">The model builder to configure.</param>
    /// <param name="context">The context being built.</param>
    /// <returns>The model builder for chaining.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when an <see cref="IOwnership"/> entity cannot receive a filter, which would leave its
    /// rows readable by every user.
    /// </exception>
    /// <remarks>
    /// Filters are read-side only. A write still has to set <see cref="IOwnership.OwnerId"/> itself —
    /// nothing here populates it.
    /// <para>
    /// The filter fails closed: with no current owner, <c>OwnerId</c> is compared against null and no
    /// row matches, because the column is required. Work that legitimately spans owners — a background
    /// job, an administrator view — has to opt out with <c>IgnoreQueryFilters()</c>.
    /// </para>
    /// </remarks>
    public static ModelBuilder ApplyOwnershipFilters(this ModelBuilder modelBuilder, FinancialHorizonDbContext context)
    {
        var candidates = modelBuilder.Model.GetEntityTypes()
            .Where(e => typeof(IOwnership).IsAssignableFrom(e.ClrType))
            .ToList();

        // EF applies a query filter only to the root of a hierarchy, and never to an owned type. A
        // derived type whose root is also owned is already covered by the root's filter; anything else
        // here can never receive one, and skipping it quietly would leave its rows readable by everyone.
        var unfilterable = candidates
            .Where(e => e.IsOwned()
                        || (e.BaseType is not null && !typeof(IOwnership).IsAssignableFrom(e.GetRootType().ClrType)))
            .ToList();

        if (unfilterable.Count > 0)
            throw new InvalidOperationException(
                $"Cannot filter {string.Join(", ", unfilterable.Select(e => e.ClrType.Name))} by owner. " +
                $"EF Core applies a query filter only to the root of an inheritance hierarchy, and never to " +
                $"an owned type. Move '{nameof(IOwnership)}' onto the root entity.");

        foreach (var entityType in candidates.Where(e => e.BaseType is null))
            modelBuilder.Entity(entityType.ClrType)
                .HasQueryFilter(BuildOwnershipFilter(entityType.ClrType, context));

        return modelBuilder;
    }

    private static LambdaExpression BuildOwnershipFilter(Type entityType, FinancialHorizonDbContext context)
    {
        // Build: e => e.OwnerId == context.CurrentUserId
        var parameter = Expression.Parameter(entityType, "e");
        var ownerId = Expression.Property(parameter, nameof(IOwnership.OwnerId));

        // The constant stays typed as the concrete context: EF Core re-reads members of a captured
        // DbContext against the active instance on every query, which is what keeps the filter correct
        // once the model is cached. Capturing the scoped IUserInfo directly instead would bake the first
        // request's user into every later one — no equivalent allowance exists for an arbitrary service.
        var currentUserId = Expression.Property(Expression.Constant(context), CurrentUserIdProperty);

        return Expression.Lambda(Expression.Equal(ownerId, currentUserId), parameter);
    }
}
