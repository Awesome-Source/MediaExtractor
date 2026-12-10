namespace MediaExtractor.Cli;

/// <summary>The usage text printed by --help and when no arguments are given.</summary>
public static class HelpText
{
    public const string Text =
        """
        MediaExtractor - copies unknown photos, videos and documents from source directories
        into added_new, added_old and changed for backup. Never deletes, moves or overwrites
        user files.

        Usage:
          mediaextractor run <profile> [--dry-run] [--parallelism <n>]
              Scan the sources of <profile> and copy unknown files.
              --dry-run          Scan, hash and report only: copy nothing, write no state file.
              --parallelism <n>  Hash n files at a time (default 1; use >1 only for local disks).

          mediaextractor init <profile>
              Add a template profile named <profile> to config.json (creating config.json
              if it is missing) and create an empty known_files.json / ignored_files.json
              for it. Aborts if the profile already exists. Existing state files are left
              unchanged. Appending rewrites config.json (comments are dropped).

          mediaextractor register <profile> <directory> [--parallelism <n>]
              Add every file below <directory> (e.g. your existing archive) to the
              known_files.json of <profile>.

          Sources and <directory> may be phones without a drive letter (Windows only):
              mtp://<device>/<storage>/<folder>, e.g. mtp://Pixel 7/Internal shared storage/DCIM
              using the names Explorer shows below "This PC". They are only read.

          mediaextractor --help
              Show this text (also shown when no arguments are given).

        Files:
          %appdata%/MediaExtractor/config.json                     profiles and settings
          %appdata%/MediaExtractor/profiles/<profile>/             known_files.json,
                                                                   ignored_files.json, backup/
          <processing_directory>/                                  ignore, added_new, added_old,
                                                                   changed, reports

        Exit codes:
          0  success, no warnings
          1  completed with warnings or errors (missing source, unreadable files,
             copy failures, name collisions, interrupted run)
          2  aborted (invalid config, unknown profile, missing state file, backup failed,
             overlapping paths)
        """;
}
