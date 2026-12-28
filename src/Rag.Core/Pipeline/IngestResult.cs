namespace Rag.Core.Pipeline;

public enum IngestStatus
{
    /// <summary>A PDF that was never stored before.</summary>
    Added,
    /// <summary>A new version was stored and the old one hidden.</summary>
    Updated,
    /// <summary>A hidden version is visible again.</summary>
    Restored,
    Unchanged,
    /// <summary>The PDF is gone, so its chunks can't be found any more.</summary>
    Hidden,
    /// <summary>The PDF couldn't be processed. If an older version was visible, it still is.</summary>
    Failed,
}

/// <summary>What happened to one PDF. The page and chunk counts are 0 if it didn't have to be read.</summary>
public sealed record IngestResult(string SourceFile, IngestStatus Status)
{
    public int Version { get; init; }
    public int Pages { get; init; }
    public int Chunks { get; init; }

    /// <summary>True if the PDF was a scan, so its text may contain mistakes.</summary>
    public bool UsedOcr { get; init; }

    /// <summary>Pages that contain only an image, in a PDF where other pages have text.</summary>
    public IReadOnlyList<int> UnreadPages { get; init; } = [];

    /// <summary>Why the PDF failed, or null.</summary>
    public string? Error { get; init; }
}
