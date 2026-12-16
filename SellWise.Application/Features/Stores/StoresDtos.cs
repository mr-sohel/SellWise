namespace SellWise.Application.Features.Stores;

public sealed record ActiveStoreDto(Guid StoreId, string Role);

public sealed record StoreOptionDto(Guid Id, string Name);

public sealed record LayoutContextDto(IReadOnlyList<StoreOptionDto> Stores, int UnreadAlertCount);

public sealed record AuthSessionDto(Guid StoreId, string Role);
