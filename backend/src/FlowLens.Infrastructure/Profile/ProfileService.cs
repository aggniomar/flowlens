using FlowLens.Application.Auth;
using FlowLens.Application.Common;
using FlowLens.Application.Profile;
using FlowLens.Domain.Users;
using FlowLens.Infrastructure.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace FlowLens.Infrastructure.Profile;

public sealed partial class ProfileService(UserManager<User> userManager, ILogger<ProfileService> logger) : IProfileService
{
    public async Task<Result<UserResponse>> GetAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is null ? AuthErrors.UserNotFound : user.ToResponse();
    }

    public async Task<Result<UserResponse>> UpdateAsync(Guid userId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return AuthErrors.UserNotFound;
        }

        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
        user.PhoneNumber = request.Phone.Trim();
        user.JobTitle = request.JobTitle.Trim();
        user.Company = request.Company.ToCompanyInfo();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return new AppError("profile-update-failed", string.Join(" ", result.Errors.Select(e => e.Description)), ErrorKind.Validation);
        }

        return user.ToResponse();
    }

    public async Task<Result> DeleteAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
        {
            return AuthErrors.UserNotFound;
        }

        // Refresh tokens are removed by cascade; projects and tokens will cascade the same way (EF-12).
        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            return new AppError("account-delete-failed", string.Join(" ", result.Errors.Select(e => e.Description)), ErrorKind.Validation);
        }

        LogAccountDeleted(logger, userId);
        return Result.Success();
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} deleted their account")]
    private static partial void LogAccountDeleted(ILogger logger, Guid userId);
}
