using FlowLens.Application.Common;
using FlowLens.Application.Credentials;
using FlowLens.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FlowLens.Infrastructure.Credentials;

/// <summary>Saved tokens of the current user (query filter on the user). The token value never leaves the server.</summary>
public sealed class CredentialService(AppDbContext db) : ICredentialService
{
    public async Task<IReadOnlyList<CredentialResponse>> ListAsync(CancellationToken cancellationToken = default) =>
        await db.ProviderCredentials
            .AsNoTracking()
            .OrderBy(c => c.Host)
            .Select(c => new CredentialResponse(
                c.Id, c.Provider.ToString(), c.Host, c.ExternalLogin, c.Status.ToString(), c.CreatedAt, c.UpdatedAt))
            .ToListAsync(cancellationToken);

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var credential = await db.ProviderCredentials.SingleOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (credential is null)
        {
            return CredentialErrors.NotFound;
        }

        // Repositories that used it keep their data; their CredentialId becomes null (ON DELETE SET NULL).
        db.ProviderCredentials.Remove(credential);
        await db.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
