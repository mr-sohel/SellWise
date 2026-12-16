namespace SellWise.Application.Features.Settings;

public sealed record ProfileDto(string Email, string StoreName, string OwnerName, string Role);

public sealed record StaffMemberDto(
    string UserId,
    string Email,
    string FullName,
    string Role,
    DateTime JoinedAt);

public sealed record IdentityResultDto(bool Succeeded, IReadOnlyList<string> Errors) {
    public static IdentityResultDto Ok() => new(true, Array.Empty<string>());

    public static IdentityResultDto Fail(IEnumerable<string> errors) => new(false, errors.ToArray());
}

public sealed record UserInfoDto(string Id, string Email, string? DisplayName);

public enum SignInOutcome {
    Success,
    InvalidCredentials,
    LockedOut
}
