namespace IPTVPlayer;

public enum PlaylistItemType
{
    Live,
    Radio,
    Music,
    Movie,
    Series,
    Favorite
}

public sealed record PlaylistItem(
    string Name,
    string Url,
    PlaylistItemType ItemType,
    int ItemId = 0,
    string? ContainerExtension = null,
    string? EpgChannelId = null,
    string? CategoryId = null,
    string? CategoryName = null,
    string? OriginalName = null,
    string? SourceKey = null,
    string? LogoUrl = null,
    int? SourceOrder = null,
    int FavoriteListIndex = 1)
{
    public override string ToString() => Name;
}
