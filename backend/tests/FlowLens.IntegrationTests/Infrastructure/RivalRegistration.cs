using System.Collections.Concurrent;
using FlowLens.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FlowLens.IntegrationTests.Infrastructure;

/// <summary>
/// Replays two registrations at the same moment. The in-memory database has no unique index, so for the chosen
/// e-mails the account is saved first (as if by the other request), then the save fails like PostgreSQL's would.
/// </summary>
public sealed class RivalRegistration : SaveChangesInterceptor
{
    private readonly ConcurrentDictionary<string, bool> _emails = new(StringComparer.OrdinalIgnoreCase);

    public void For(string email) => _emails[email] = true;

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        var context = eventData.Context!;
        if (!context.ChangeTracker.Entries<User>().Any(e => e.State == EntityState.Added && _emails.TryRemove(e.Entity.Email!, out _)))
        {
            return result;
        }

        await context.SaveChangesAsync(cancellationToken);
        throw new DbUpdateException("duplicate key value violates unique constraint \"UserNameIndex\"");
    }
}
