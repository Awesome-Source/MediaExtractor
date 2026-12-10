namespace MediaExtractor.Copying;

/// <summary>The outcome of one copy job.</summary>
public enum CopyStatus
{
    /// <summary>Copied and verified.</summary>
    Copied,

    /// <summary>A file with the same content already exists at the target path; nothing was written.</summary>
    AlreadyPresent,

    /// <summary>Copy or verification failed; a partially written target file is kept.</summary>
    Failed,

    /// <summary>Skipped because the run was interrupted.</summary>
    NotCopied,
}
