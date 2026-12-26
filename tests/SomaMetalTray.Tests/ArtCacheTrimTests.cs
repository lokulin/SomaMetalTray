using SomaMetalTray;
using Xunit;

namespace SomaMetalTray.Tests;

public sealed class ArtCacheTrimTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("artcache-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private string Add(string name, int bytes, int minutesAgo)
    {
        string path = Path.Combine(_dir, name);
        File.WriteAllBytes(path, new byte[bytes]);
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(-minutesAgo));
        return path;
    }

    private string[] Names() => Directory.GetFiles(_dir).Select(p => Path.GetFileName(p)).Order().ToArray();

    [Fact]
    public void Under_the_cap_nothing_is_removed()
    {
        Add("a.jpg", 100, 2);
        Add("b.miss", 10, 1);
        ArtCacheTrim.Trim(_dir, 110);
        Assert.Equal(new[] { "a.jpg", "b.miss" }, Names());
    }

    [Fact]
    public void Least_recently_used_entry_goes_first_with_its_sidecars()
    {
        Add("old.jpg", 100, 30);
        Add("old.jpg.url", 10, 30);
        Add("old.jpg.duration", 3, 30);
        Add("mid.jpg", 100, 20);
        Add("new.jpg", 100, 10);
        ArtCacheTrim.Trim(_dir, 250);
        Assert.Equal(new[] { "mid.jpg", "new.jpg" }, Names());
    }

    [Fact]
    public void Touching_an_entry_keeps_it()
    {
        string used = Add("used.jpg", 100, 30);
        Add("idle.jpg", 100, 20);
        ArtCacheTrim.Touch(used);
        ArtCacheTrim.Trim(_dir, 100);
        Assert.Equal(new[] { "used.jpg" }, Names());
    }

    [Fact]
    public void Locked_file_is_skipped_without_throwing()
    {
        string locked = Add("locked.jpg", 100, 30);
        Add("locked.jpg.url", 10, 30);
        Add("next.jpg", 100, 20);
        Add("new.jpg", 100, 10);
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.None))
            ArtCacheTrim.Trim(_dir, 220);
        Assert.Equal(new[] { "locked.jpg", "locked.jpg.url", "new.jpg" }, Names());
    }

    [Fact]
    public void Station_logo_is_left_alone_and_not_counted()
    {
        Add("_station_logo.jpg", 500, 60);
        Add("a.jpg", 100, 5);
        ArtCacheTrim.Trim(_dir, 100);
        Assert.Equal(new[] { "_station_logo.jpg", "a.jpg" }, Names());
    }

    [Fact]
    public void Missing_folder_and_missing_file_are_ignored()
    {
        ArtCacheTrim.Trim(Path.Combine(_dir, "nope"), 1);
        ArtCacheTrim.Touch(Path.Combine(_dir, "nope.jpg"));
    }
}
