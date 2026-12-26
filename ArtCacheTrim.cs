using System;
using System.IO;
using System.Linq;

namespace SomaMetalTray;

/// <summary>
/// Keeps the disk art cache under a size cap, evicting the least recently used entry first.
/// An entry is every file sharing a name up to the first dot ("&lt;hash&gt;.jpg" and its
/// sidecars, or "&lt;hash&gt;.miss"); its last use is the newest last-write time among them.
/// Files starting with "_" (the station logo) are neither counted nor removed.
/// </summary>
internal static class ArtCacheTrim
{
    public const long MaxBytes = 100L * 1024 * 1024;

    /// <summary>Marks an entry as just used. Never throws.</summary>
    public static void Touch(string path)
    {
        try
        {
            if (File.Exists(path))
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow);
        }
        catch
        {
            // Best-effort - the entry just looks a bit older than it is.
        }
    }

    /// <summary>
    /// Deletes old entries until the cache fits <paramref name="maxBytes"/>. A file that can't be
    /// deleted (open elsewhere, read-only) is left for a later run. Never throws.
    /// </summary>
    public static void Trim(string directory, long maxBytes = MaxBytes)
    {
        try
        {
            var entries = new DirectoryInfo(directory).GetFiles()
                .Where(f => !f.Name.StartsWith('_'))
                .GroupBy(f => f.Name.Split('.')[0])
                // The image (shortest name) goes first, so a locked one keeps its sidecars.
                .Select(g => g.OrderBy(f => f.Name.Length).ToArray())
                .OrderBy(files => files.Max(f => f.LastWriteTimeUtc))
                .ToList();

            long total = entries.Sum(files => files.Sum(f => f.Length));
            foreach (FileInfo[] files in entries)
            {
                if (total <= maxBytes)
                    return;

                foreach (FileInfo file in files)
                {
                    long length = file.Length;
                    try
                    {
                        file.Delete();
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                    {
                        break;
                    }
                    total -= length;
                }
            }
        }
        catch
        {
            // Best-effort - a cache that can't be listed just isn't trimmed this time.
        }
    }
}
