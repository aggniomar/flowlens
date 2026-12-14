using FlowLens.Application.Auth;
using FlowLens.Application.Common;

namespace FlowLens.Application.Profile;

/// <summary>Current user's profile: read, update (EF-11) and delete the account (EF-12).</summary>
public interface IProfileService
{
    Task<Result<UserResponse>> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Result<UserResponse>> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default);

    Task<Result> DeleteAsync(Guid userId, CancellationToken cancellationToken = default);
}
