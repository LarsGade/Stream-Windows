namespace IPTVPlayer;

public sealed record PlaylistItem(string Name, string Url)
{
    public override string ToString() => Name;
}
