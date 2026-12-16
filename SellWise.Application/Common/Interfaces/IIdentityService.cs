using SellWise.Application.Features.Settings;

namespace SellWise.Application.Common.Interfaces;

/// <summary>
/// Application-facing identity boundary. Infrastructure implements it with ASP.NET Core
/// Identity, so handlers never reference UserManager or SignInManager.
/// </summary>
public interface IIdentityService
{
    Task<SignInOutcome> PasswordSignInAsync(
        string email,
        string password,
        bool persistent,
        CancellationToken cancellationToken = default);

    Task SignInAsync(string userId, bool persistent, CancellationToken cancellationToken = default);

    Task SignOutAsync(CancellationToken cancellationToken = default);

    Task<IdentityResultDto> CreateUserAsync(
        string email,
        string password,
        string? displayName,
        CancellationToken cancellationToken = default);

    Task<UserInfoDto?> FindByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<UserInfoDto?> GetUserAsync(string userId, CancellationToken cancellationToken = default);

    Task<string?> GetDisplayNameAsync(string userId, CancellationToken cancellationToken = default);

    Task<IdentityResultDto> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default);

    Task<IdentityResultDto> UpdateDisplayNameAsync(
        string userId,
        string displayName,
        CancellationToken cancellationToken = default);

    Task RefreshSignInAsync(string userId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StaffMemberDto>> GetStaffAsync(
        Guid storeId,
        CancellationToken cancellationToken = default);
}
