using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SellWise.Application.Common.Interfaces;
using SellWise.Application.Features.Settings;

namespace SellWise.Infrastructure.Identity;

/// <summary>ASP.NET Core Identity behind the Application-layer boundary.</summary>
public sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly Persistence.AppDbContext _db;

    public IdentityService(
        UserManager<ApplicationUser> users,
        SignInManager<ApplicationUser> signIn,
        Persistence.AppDbContext db)
    {
        _users = users;
        _signIn = signIn;
        _db = db;
    }

    public async Task<SignInOutcome> PasswordSignInAsync(
        string email,
        string password,
        bool persistent,
        CancellationToken cancellationToken = default)
    {
        var result = await _signIn.PasswordSignInAsync(
            email,
            password,
            isPersistent: persistent,
            lockoutOnFailure: true);

        if (result.IsLockedOut)
            return SignInOutcome.LockedOut;

        return result.Succeeded ? SignInOutcome.Success : SignInOutcome.InvalidCredentials;
    }

    public async Task SignInAsync(
        string userId,
        bool persistent,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user != null)
            await _signIn.SignInAsync(user, isPersistent: persistent);
    }

    public Task SignOutAsync(CancellationToken cancellationToken = default) =>
        _signIn.SignOutAsync();

    public async Task<IdentityResultDto> CreateUserAsync(
        string email,
        string password,
        string? displayName,
        CancellationToken cancellationToken = default)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            OwnerName = displayName
        };

        var result = await _users.CreateAsync(user, password);
        return ToDto(result);
    }

    public async Task<UserInfoDto?> FindByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByEmailAsync(email);
        return user == null ? null : ToDto(user);
    }

    public async Task<UserInfoDto?> GetUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        return user == null ? null : ToDto(user);
    }

    public async Task<string?> GetDisplayNameAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null)
            return null;

        return !string.IsNullOrWhiteSpace(user.OwnerName) ? user.OwnerName : user.UserName;
    }

    public async Task<IdentityResultDto> ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null)
            return IdentityResultDto.Fail(new[] { "User not found." });

        var result = await _users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!result.Succeeded)
            return ToDto(result);

        await _signIn.RefreshSignInAsync(user);
        return IdentityResultDto.Ok();
    }

    public async Task<IdentityResultDto> UpdateDisplayNameAsync(
        string userId,
        string displayName,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user == null)
            return IdentityResultDto.Fail(new[] { "User not found." });

        user.OwnerName = displayName;
        return ToDto(await _users.UpdateAsync(user));
    }

    public async Task RefreshSignInAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user != null)
            await _signIn.RefreshSignInAsync(user);
    }

    public async Task<IReadOnlyList<StaffMemberDto>> GetStaffAsync(
        Guid storeId,
        CancellationToken cancellationToken = default)
    {
        return await (
                from membership in _db.StoreMembers.AsNoTracking()
                join user in _db.Users on membership.UserId equals user.Id
                where membership.StoreId == storeId
                orderby membership.CreatedAt
                select new StaffMemberDto(
                    membership.UserId,
                    user.Email ?? string.Empty,
                    user.OwnerName ?? user.UserName ?? string.Empty,
                    membership.Role,
                    membership.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    private static UserInfoDto ToDto(ApplicationUser user) =>
        new(user.Id, user.Email ?? string.Empty, user.OwnerName ?? user.UserName);

    private static IdentityResultDto ToDto(IdentityResult result) =>
        result.Succeeded
            ? IdentityResultDto.Ok()
            : IdentityResultDto.Fail(result.Errors.Select(e => e.Description));
}
