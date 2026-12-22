# Cleanup rules

Rules are data files built into the app. Users can exclude folders, but cannot add deletion rules in version 1.

Use **Settings** or **Clean → Excluded folders** to edit the same list. After a change, run **Check for files** again. Exclusions apply to Clean and do not control the Organize preview.

## Rules for version 1

| ID | What | Where | Conditions | Action | Selected by default |
|---|---|---|---|---|---|
| `user-temp` | Temporary files | `%LOCALAPPDATA%\Temp` | Created and modified over 3 days ago | Permanent | Yes |
| `crash-dumps` | App crash files | `%LOCALAPPDATA%\CrashDumps` | Over 7 days old | Permanent | Yes |
| `error-reports` | Windows error reports | `%LOCALAPPDATA%\Microsoft\Windows\WER\ReportArchive` and `ReportQueue` | Over 7 days old | Permanent | Yes |
| `shader-cache` | Graphics cache | `%LOCALAPPDATA%\D3DSCache` | Over 7 days old | Permanent | Yes |
| `thumbnails` | Picture preview cache | `%LOCALAPPDATA%\Microsoft\Windows\Explorer` | Name matches `thumbcache_*.db` | Permanent | No |
| `chrome-cache` | Chrome cache | Chrome profiles | Chrome is closed | Permanent | Yes |
| `edge-cache` | Edge cache | Edge profiles | Edge is closed | Permanent | Yes |
| `firefox-cache` | Firefox cache | Firefox local profiles | Firefox is closed | Permanent | Yes |
| `partial-downloads` | Unfinished downloads | Downloads | `.crdownload`, `.part`, `.partial` or `.download`, over 7 days old | Recycle | No |
| `old-installers` | Old installers | Downloads | `.exe`, `.msi`, `.msix` or `.appx`, over 30 days old | Recycle | No |
| `recycle-bin` | Recycle Bin | Windows function | Not empty | Permanent | No |

"Over N days old" always means **both** the created and modified times are older. Installers often extract files that keep an old modified time.

### Browser folders

Only these folder names, directly inside a detected profile:

- Chrome and Edge: `Cache`, `Code Cache`, `GPUCache`
- Firefox: `cache2` in the profile under `%LOCALAPPDATA%`

Never touch cookies, history, bookmarks, passwords, sessions, extensions or site storage.

## Behaviour

- Remove files, then remove folders only if they are empty. Never remove the rule's own root folder.
- Skip files that are in use. This is normal, especially for `thumbnails` and `user-temp`.
- If a required app is running, show "Close Chrome to clean this". Never close it for the user.
- `%LOCALAPPDATA%` comes from the Windows known-folder function, not from an environment variable.
- Find Downloads through the known-folder function too, because users can move it.
- If a root is missing, is a link, or is not where expected, skip the rule and say so.

## Rule format

```json
{
  "id": "crash-dumps",
  "version": 1,
  "name": "App crash files",
  "explanation": "Files saved when an app crashed. Useful only for investigating that crash.",
  "risk": "low",
  "action": "permanent",
  "selectedByDefault": true,
  "knownFolder": "LocalAppData",
  "relativePaths": ["CrashDumps"],
  "match": { "names": ["*"], "minimumAgeDays": 7, "maximumDepth": 1 },
  "requiresClosed": [],
  "evidence": "Link to the official documentation, plus the date it was checked"
}
```

## Loading and review

The app reads the embedded `DiskWise.Core/Cleanup/Rules.json` catalog. Each ID has an approved version, source, exact paths, patterns, depth, age, browser requirement, action and default selection. An invalid or incomplete catalog stops analysis. The evidence links are for maintainers and are never fetched by the app.

Depth 1 covers files directly in the root. Recursive rules stop at depth 64. Downloads uses the known folder itself. Chrome and Edge use profile directories with a Preferences file. Firefox uses local profiles with a matching roaming profile containing prefs.js. The bin has no file patterns or paths. Windows supplies its totals and empties it only after a separate confirmation.

Exclusions are saved locally in `%LOCALAPPDATA%\DiskWise\exclusions.json`. Changing them invalidates the preview. They apply to scanned folders. Emptying the Recycle Bin covers the entire bin across drives.

## History

Clean records counts locally after a run. The results screen shows file details for the current run. History keeps only totals and the date. Use the Windows Recycle Bin to restore recycled files. Permanent deletions have no Undo.

## Adding a rule

A rule is accepted only when all of these are true:

1. Official documentation or direct observation shows that the data can be recreated or is disposable. Put this in `evidence`.
2. The path is exact. No wildcards in folder names, except browser profiles found by dedicated code.
3. `selectedByDefault` is true only for low-risk data that the owning app recreates by itself.
4. Files a person may have made or downloaded use `recycle`, never `permanent`.
5. Tests cover files that match, files that must not match, and links inside the root.
6. The rule is written from scratch, not copied from another project.

## Rejected for version 1

| Idea | Reason |
|---|---|
| Windows Update files and Delivery Optimization | Need administrator rights |
| Prefetch | Frees little and Windows rebuilds it |
| `.bak` and `.old` files | May be real backups |
| Leftover app folders | Requires guessing |
| Registry entries | Risky and frees almost no space |
