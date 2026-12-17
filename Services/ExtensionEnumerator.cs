using file_deduplicator.Models;

namespace file_deduplicator.Services;

public class ExtensionEnumerator
{
    public static async Task<ExtensionEnumeratorResult> GetExtensionsAsync(
        string rootPath,
        bool listInaccessible,
        bool includeHidden,
        bool includeSystem)
    {
        return await Task.Run(() =>
        {
            return GetExtensions(rootPath, listInaccessible, includeHidden, includeSystem);
        });
    }

    public static ExtensionEnumeratorResult GetExtensions(
        string rootPath,
        bool listInaccessible,
        bool includeHidden,
        bool includeSystem)
    {
        var extensions = new Dictionary<string, int>();
        var inaccessiblePaths = new List<InaccessiblePath>();

        var stopwatch = new System.Diagnostics.Stopwatch();
        stopwatch.Start();

        try
        {
            var fileSystemEntries = Directory.EnumerateFileSystemEntries(
                path: rootPath,
                searchPattern: "*",
                enumerationOptions: new()
                {
                    RecurseSubdirectories = true,
                    IgnoreInaccessible = !listInaccessible,
                    AttributesToSkip = GetAttributesToSkip(includeHidden, includeSystem),
                }
            );

            foreach (var entry in fileSystemEntries)
            {
                try
                {
                    var extension = Path.GetExtension(entry);
                    var isExtensionAlreadyEntered = extensions.TryGetValue(extension, out var count);
                    extensions[extension] = isExtensionAlreadyEntered ? count + 1 : 1;
                }
                catch (Exception ex)
                {
                    inaccessiblePaths.Add(new(entry, ex.Message));
                }
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            inaccessiblePaths.Add(new InaccessiblePath(rootPath, ex.Message));
            return new ExtensionEnumeratorResult(
                Extensions: [],
                InaccessiblePaths: inaccessiblePaths,
                SearchDuration: stopwatch.ElapsedMilliseconds
            );
        }

        stopwatch.Stop();

        return new ExtensionEnumeratorResult(
            Extensions: extensions
                .OrderByDescending(e => e.Value)
                .Select(e => new Extension(e.Key, e.Value)),
            InaccessiblePaths: inaccessiblePaths,
            SearchDuration: stopwatch.ElapsedMilliseconds
        );
    }

    private static FileAttributes GetAttributesToSkip(bool includeHidden, bool includeSystem)
    {
        var attributesToSkip = FileAttributes.Hidden | FileAttributes.System;

        if (includeHidden)
            attributesToSkip ^= FileAttributes.Hidden;
        if (includeSystem)
            attributesToSkip ^= FileAttributes.System;

        return attributesToSkip;
    }
}