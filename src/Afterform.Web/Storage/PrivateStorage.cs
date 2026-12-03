namespace Afterform.Web.Storage;

public sealed record PrivateStorage(string Root, string Staging, string Files, string Keys)
{
    public static PrivateStorage Initialize(IConfiguration configuration, string webRoot)
    {
        var publicRoot = Path.GetFullPath(webRoot);
        var privateRoot = ReadPath(configuration, "Storage:RootPath");
        var keys = ReadPath(configuration, "Storage:DataProtectionKeysPath");
        if (Overlaps(publicRoot, privateRoot) || Overlaps(publicRoot, keys) || Overlaps(privateRoot, keys))
            throw new FoundationConfigurationException("Static files, private storage and key storage must use disjoint directories.");

        var staging = Path.Combine(privateRoot, "staging");
        var files = Path.Combine(privateRoot, "files");
        try
        {
            foreach (var path in new[] { privateRoot, staging, files, keys })
            {
                RejectLinkedAncestors(path);
                Directory.CreateDirectory(path);
                using var probe = new FileStream(Path.Combine(path, $".write-check-{Guid.NewGuid():N}"),
                    FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new FoundationConfigurationException("Private storage and key directories must be accessible.");
        }
        return new(privateRoot, staging, files, keys);
    }

    private static string ReadPath(IConfiguration configuration, string key)
    {
        var value = configuration[key];
        if (string.IsNullOrWhiteSpace(value) || !Path.IsPathFullyQualified(value))
            throw new FoundationConfigurationException($"{key} must be an absolute directory path.");
        return Path.GetFullPath(value);
    }

    internal static void RejectLinkedAncestors(string path)
    {
        for (DirectoryInfo? parent = new(path); parent is not null; parent = parent.Parent)
            if (parent.Exists && parent.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new FoundationConfigurationException("Private storage and key paths cannot traverse symbolic links.");
    }

    internal static bool Overlaps(string first, string second) => Contains(first, second) || Contains(second, first);

    private static bool Contains(string parent, string child)
    {
        var relative = Path.GetRelativePath(parent, child);
        return !Path.IsPathRooted(relative) && relative != ".."
            && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
