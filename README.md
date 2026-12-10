# MediaExtractor

MediaExtractor is a command-line tool. It copies **unknown** files (mainly photos, videos and documents) from source directories, typically a phone mounted as a file system or folders on a PC, into three target directories:

| Target      | Contents                                                                                      |
|-------------|-----------------------------------------------------------------------------------------------|
| `added_new` | Unknown files modified after the last run                                                     |
| `added_old` | Unknown files modified at or before the last run (files that earlier runs missed)              |
| `changed`   | Unknown files with the same file name as a known file (probably edited versions of known files) |

A file is *unknown* if its content (SHA-256) is in neither `known_files.json` nor `ignored_files.json` of the profile being run.

The configuration contains one or more **profiles** (for example one per phone). Each profile has its own sources, its own processing directory with the target folders, and its own state files.

The tool only extracts new files for backup. It does not restore backups.

## Safety guarantees

- **The tool never deletes, moves, renames or overwrites a user file.** This covers the source, ignore and target directories. It only reads files and creates new ones (`FileMode.CreateNew`).
- Source files are opened read-only with `FileShare.Read`. Their timestamps and attributes are never changed.
- The tool overwrites only its own state files, `known_files.json` and `ignored_files.json`. Before each change it writes a timestamped backup to the backup directory. It then writes a temp file and swaps it in with `File.Replace`, so a crash never leaves a half-written state file.
- If a target file name is already taken by a file with different content, the copy gets a suffix (`IMG_1_1.jpg`, `IMG_1_2.jpg`, …). Such name collisions are listed in the report.
- Every copy is checked by hashing the target file. A failed copy is kept (never deleted), listed as a copy failure and not registered as known.
- At startup the tool checks that neither the processing directory nor the profile's state folder lies inside a source directory, and that no source lies inside one of them. If either is the case, it aborts.

## Requirements

- .NET 10 SDK
- Sources are normal file system paths or, on Windows, phone paths (`mtp://…`, see [Phones without a drive letter](#phones-without-a-drive-letter-windows)). On Linux, use for example a gvfs/MTP mount. MediaExtractor does not use ADB.

## Phones without a drive letter (Windows)

A phone connected over USB in file-transfer mode shows up in Explorer below "This PC", but it has no drive letter. Such folders are written as

```
mtp://<device>/<storage>/<folder>/…
```

for example `mtp://Pixel 7/Internal shared storage/DCIM`. The segments are the names Explorer shows: the device name below "This PC", then the storage, then the folders. Both `/` and `\` work as separators, and names are compared case-insensitively. Such paths can be used as `source_directories` paths and as the `register` directory, but not as `processing_directory`.

- Unlock the phone and allow file access ("File transfer" / "MTP" on Android). Otherwise the storage is not visible, and the source is reported as "directory does not exist".
- If an `mtp://` source or `register` directory does not exist, the tool lists all connected devices and their storages as `mtp://` paths, ready to paste into `config.json`:

  ```
  Connected devices (paste a path into config.json and append the folder, e.g. /DCIM):
    mtp://Pixel 7/Internal shared storage
  ```

- `mtp://` covers portable devices only. Drives and other folders below "This PC" are not reachable this way; use their normal paths.
- MediaExtractor reads files through the Windows Shell, just as Explorer does. It never writes to the phone.
- Keep `--parallelism` at 1 (the default). Phones get slower with parallel access.
- If the phone does not report a modification date for a file, the file counts as old.

## Building and testing

```
dotnet build MediaExtractor.slnx
dotnet test MediaExtractor.slnx
```

The executable is called `mediaextractor` (`mediaextractor.exe` on Windows). Publish it with, for example:

```
dotnet publish MediaExtractor/MediaExtractor.csproj -c Release -o publish
```

## File locations

The configuration and the state files live in the application data folder of the current user, independent of the working directory:

```
%appdata%/MediaExtractor/
  config.json                          profiles and settings
  profiles/<profile>/known_files.json  state of the profile
  profiles/<profile>/ignored_files.json
  profiles/<profile>/backup/           timestamped backups of the state files
```

On Linux and macOS, `%appdata%` is the folder .NET reports as `ApplicationData` (usually `~/.config`).

Each profile's `processing_directory` holds the folders the tool works with. They are created if they are missing:

```
<processing_directory>/
  ignore/      files you never want to see again
  added_new/   targets (see the table above)
  added_old/
  changed/
  reports/     run reports
```

## Setup

1. **Create a profile and its state files:**

   ```
   mediaextractor init phone
   ```

   If there is no `config.json` yet, this creates one with a template profile `phone` as its first profile. Otherwise it appends the template profile to the existing `config.json`. The file is rewritten, so comments and custom formatting are lost. If a profile with that name already exists, init aborts and changes nothing. For the new profile it also creates an empty `known_files.json` (`last_run_utc: null`) and an empty `ignored_files.json`. Existing state files are never overwritten.

2. **Edit the new profile in `config.json`** (see [Configuration](#configuration)). Run `mediaextractor init <profile>` again for each additional profile.

3. **Register your existing archive once per profile**, so that everything you have already backed up counts as known:

   ```
   mediaextractor register phone D:/Photos/Archive
   ```

   This hashes every file below the directory and adds it to the profile's `known_files.json`. A relative directory is resolved against the current working directory. Exclude patterns apply. It backs up `known_files.json` first and does not change `last_run_utc`. You can run `register` again at any time; files that are already known are skipped.

## Workflow

1. Connect the phone, either reachable as a normal path or as an `mtp://` path, and run:

   ```
   mediaextractor run phone
   ```

   To preview the result first, use `mediaextractor run phone --dry-run`. Running `mediaextractor` without arguments shows the help.

2. Review `added_new`, `added_old` and `changed` in the processing directory. Each contains one sub-folder per source (the source `name`), which mirrors the folder structure of the source.

3. Copy files that you never want to see again into the **ignore** folder of the processing directory. The next run adds them to `ignored_files.json`. You can then empty the ignore folder or keep the files there.

4. Move the remaining files into your archive manually.

Files copied by a run are added to `known_files.json` (when `register_copied_files` is `true`), so the next run does not offer them again.

### How files are classified

Hashing a file means reading all of its content, which is slow over MTP. So the tool first compares each source file's metadata with the state files. A file whose name (case-insensitive), size and last-write time all match an entry in `ignored_files.json` or `known_files.json` is skipped as ignored or known without being hashed. A file that matches a known entry whose hash is also in `ignored_files.json` counts as ignored. The report shows how many files were matched this way. One limitation follows: a file that was edited but kept its name, size and last-write time is treated as known.

Every other source file is hashed and checked in this order:

1. **Ignored**: the hash is in `ignored_files.json`. The file is skipped.
2. **Known**: the hash is in `known_files.json`. The file is skipped.
3. **Changed**: the file name (case-insensitive) equals the `file_name` of a known file. The file goes to `changed`.
4. **New**: the last-write time is after `last_run_utc`, or there has been no run yet. The file goes to `added_new`.
5. **Old**: all other files go to `added_old`.

Only the last-write time is used for decisions. Creation times are recorded but are unreliable: copying resets them, MTP does not provide them, and not every Linux file system supports them. Unknown content that occurs several times in one run is copied once. The first occurrence wins, and the others are listed in the report as *duplicates within run*.

`last_run_utc` is set to the **start** time of a complete run. Files that appear on the phone during a run therefore count as new next time.

### Ctrl+C

The first Ctrl+C finishes the current file, skips the remaining files, writes the state for the files copied so far and prints the summary. **`last_run_utc` is not updated**, because the run was incomplete. A second Ctrl+C terminates immediately.

## Commands

| Command | Description |
|---|---|
| `mediaextractor run <profile> [--dry-run] [--parallelism <n>]` | Scans, classifies and copies for `<profile>`. Files that do not match a state entry by name, size and last-write time are hashed. With `--dry-run`, everything is scanned, matched, hashed and reported, but no file is copied and no state file is written. The state files are still backed up. `--parallelism <n>` hashes n files at a time. The default is 1, which is best for phones over MTP; use more only for local disks. |
| `mediaextractor init <profile>` | Adds a template profile `<profile>` to `config.json`, creating the file if it is missing, and creates empty state files for it. Aborts if the profile already exists. Never overwrites state files. |
| `mediaextractor register <profile> <directory> [--parallelism <n>]` | Adds all files below `<directory>` to the profile's `known_files.json`. |
| `mediaextractor --help` | Shows usage information. This is also shown when no arguments are given. |

Profile names are compared case-insensitively.

## Configuration

`%appdata%/MediaExtractor/config.json`:

```json
{
  "schema_version": 2,
  "progress_interval": 100,
  "profiles": [
    {
      "name": "phone",
      "source_directories": [
        { "name": "phone-dcim",     "path": "D:/PhoneMount/DCIM" },
        { "name": "phone-whatsapp", "path": "D:/PhoneMount/Android/media/com.whatsapp/WhatsApp/Media" },
        { "name": "phone-camera",   "path": "mtp://Pixel 7/Internal shared storage/DCIM/Camera" }
      ],
      "processing_directory": "D:/MediaExtractor/phone",
      "exclude_patterns": ["**/.thumbnails/**", "**/.trashed-*", "**/.nomedia", "**/Thumbs.db", "**/desktop.ini"],
      "register_copied_files": true
    }
  ]
}
```

| Field | Required | Description |
|---|---|---|
| `schema_version` | yes | Must be `2`. |
| `progress_interval` | no (default 100) | Prints a progress line every n files. Applies to all profiles. |
| `profiles` | yes | At least one profile. |

Fields of a profile:

| Field | Required | Description |
|---|---|---|
| `name` | yes | A short, unique label of letters, digits, `.`, `_` and `-` (compared case-insensitively). It is the `<profile>` argument of `run`, `register` and `init` and the name of the profile's state folder. |
| `source_directories` | yes | Directories to scan. `name` is a short label of the same kind, unique within the profile. It is used as the sub-folder in the target directories. `path` is the directory, either a file system path or an `mtp://` phone path (Windows only). |
| `processing_directory` | yes | Holds the `ignore`, `added_new`, `added_old`, `changed` and `reports` folders. |
| `exclude_patterns` | no | Glob patterns, relative to each source directory and case-insensitive, for files to skip. `**` matches any number of folders. |
| `register_copied_files` | no (default `true`) | Adds successfully copied and verified files to `known_files.json`. |

Relative paths are resolved against `%appdata%/MediaExtractor`. All output folders are created if they are missing. Unknown fields are rejected, so typos are caught.

## State files

Each profile has its own state files in `%appdata%/MediaExtractor/profiles/<profile>/`. `known_files.json` lists files that have already been extracted or archived. `ignored_files.json` lists files that are known to exist but are intentionally not backed up. Both are keyed by `sha256`, use UTC ISO 8601 timestamps, and are sorted by `first_seen_utc` / `added_utc` and then by `sha256`, which keeps diffs stable. If the same hash appears in both files, the tool prints a warning and treats the file as ignored.

If a profile's state files are missing, `run` and `register` abort. `mediaextractor init <profile>` creates state files only for a profile it adds.

Backups: `profiles/<profile>/backup/known_files_<yyyy>_<MM>_<dd>__<HH>_<mm>_<ss>.json`, with the same name pattern for `ignored_files`. The time is local. If the name is taken, `_2`, `_3`, … is appended.

## Reports

Each run prints a summary and writes `<processing_directory>/reports/report_<yyyy>_<MM>_<dd>__<HH>_<mm>_<ss>.json` (machine-readable) and a `.txt` file with the summary text. The report contains:

- step and total durations
- the cutoff and the new `last_run_utc`
- the newest last-write time among the entries of `known_files.json` (as loaded at the start of the run) and among all scanned source files
- files scanned per source
- files copied per target, broken down by extension
- counts: known, ignored, newly ignored, already present, duplicates, failures
- lists of missing sources, inaccessible paths, changed files, copy failures, name collisions and duplicates
- every planned copy action (source path and target path), also on a dry run; this list is only in the report files, not in the console output. Each entry also shows why the file is treated as unknown: its metadata (name, size, modification and creation time with full precision, SHA-256), the reason for its target (e.g. modified after the cutoff), and for `changed` files the metadata of the known files with the same name

## Exit codes

| Code | Meaning |
|---|---|
| `0` | Success, no warnings. |
| `1` | Completed with warnings or errors, for example: a missing source directory, inaccessible or unreadable files, copy failures, name collisions, a hash listed in both state files, or an interrupted run (Ctrl+C). |
| `2` | Aborted, for example: invalid config, unknown profile, missing or unparsable state file, failed backup, failed state write, overlapping directories, or no usable source directory. |
