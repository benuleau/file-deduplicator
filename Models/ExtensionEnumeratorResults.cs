namespace file_deduplicator.Models;

public record ExtensionEnumeratorResult(
    IEnumerable<Extension> Extensions,
    IEnumerable<InaccessiblePath> InaccessiblePaths,
    long SearchDuration
);

public record Extension(string Name, int Count);
public record InaccessiblePath(string Path, string Reason);