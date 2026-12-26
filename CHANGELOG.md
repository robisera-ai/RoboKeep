# Changelog

All notable changes to RoboKeep are documented here. The format is based on
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and this project adheres to
[Semantic Versioning](https://semver.org/).

## [1.11.0] - 2026-12-26 — Notices that reach you, a tidier main window and job editor

Things you meet every day. The notice of a new version is now a window that opens in front
of whoever asked for it, instead of a banner you had to go looking for in the main window. The
end-of-run notifications no longer queue up one every five seconds: several jobs leave a single
notice carrying their names. Selecting more than one job in the list finally runs them all —
before, only the first one started, and nothing said so. And the two busiest screens are easier
to read: the main toolbar fits on one row, and the job editor is split into tabs.

### Changed
- **The main toolbar fits on one row.** It held fifteen commands over two rows, some with the same
  icon. The everyday ones come first — Run selected, Run all, Preview, Verify, then New and Edit.
  A "…" button next to them holds Versions, Restore and Delete: Delete is the one action that
  cannot be undone, and no longer sits in plain view. Disk health and Scheduled tasks moved to a
  Tools menu on the right; Refresh, Guide and Settings became icon buttons, with a tooltip and a
  name for screen readers. History moved to the header of the run log, next to Log folder and
  Clear. Verify now has its own shield icon instead of Preview's eye.
- **Right-clicking a job opens its actions in a menu**: run, preview, verify, edit, versions,
  restore, delete.
- **The job editor is split into tabs**: General, Copy, Filters, Versions, Scheduling. It used to
  be one long page of about thirty controls. The exclusion boxes are twice as tall. The robocopy
  command preview stays below the tabs, whichever one is open, because its purpose is to show
  the effect of an option while you change it. When something is wrong on save, the editor
  opens the tab that holds the field to fix before showing the message.
- **The update notice is now a window of its own.** It used to be a banner in the main window:
  whoever pressed "Check now" in the About tab had to close Settings to go and read it. The
  window now opens in front of whoever asked for it, at startup or from Settings, with
  "What's new", "Download" (with the progress bar inside the window) and "Later".
- **"Ignore this version" is gone.** A backup program's updates carry fixes that had better not
  be silenced for good; "Later" closes the notice and the version is offered again the next day.
- **Several jobs now leave one notification instead of one each.** The notifications RoboKeep
  uses are balloon tips of the notification-area icon, and Windows shows one at a time per icon:
  six jobs meant six banners in a row, five seconds each, and six entries to dismiss by hand in
  the notification centre. The duration cannot be set by the program (the parameter has been
  deprecated since Vista: the user's accessibility setting decides), so the queue is removed at
  the root. The single notice carries the names, up to three, then "and N more". A job that
  failed still gets its own notice with its name, and the summary names the failed ones — those
  are the ones to look at — while the successful ones stay a count.
- **"Minimize to the notification area" and "Start minimized" moved to the General tab**, under
  "Window". They were in Reliability, next to free space and the pre-run checks: settings that
  all answer whether the backup went as it should. Those two only say how the window behaves.

### Fixed
- **A failed update check no longer blocks the next one for 24 hours.** The date of the last
  check was saved even when the network was missing or GitHub timed out, so an offline startup
  took the check away for a full day. A failed attempt is now retried after two hours.
- **RoboKeep left open for days now checks for updates again.** The check only ran when the
  window opened; it now also runs while the window stays open, with the same once-a-day cadence,
  and the notice never interrupts a running operation.
- **Selecting several jobs now runs all of them.** The list let you highlight as many rows as you
  liked, but "Run selected" and "Verify" took only the primary one and ignored the rest in
  silence: no message, no log line, and a backup you believed done had never started. The buttons
  now say how many rows they take ("Run selected (2)") and run them in list order. Edit, Delete,
  Versions and Restore still work on the primary row.
- **Turning off "Minimize to the notification area" now also turns off "Start minimized"**, which
  without it is greyed out: the value stayed in force although it could no longer be seen or
  changed, and RoboKeep started minimized to the taskbar with no way to tell why.
- **Disk health has a real icon again.** Its disk icon has no glyph in the icon font and was drawn
  as a stray "ˇ" — in the toolbar, in the Disk health window and in the pre-run checks. It is now
  a stethoscope.

### Downloads
- **`RoboKeep-1.11.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.11.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.10.0] - 2026-10-05 — Review fixes: versions, restore, warnings

This release comes out of a review of the 1.9.0 code. It closes several ways in which a backup with
versions, a restore or a warning could silently do the wrong thing: file names that robocopy prints
differently, "Force copy" files leaving the backup, files in use beyond a limit, restores running
during a backup, disk errors shown for the wrong disk. Nothing changes in how you use RoboKeep; the
one new feature is **"I checked, run"** for disk errors in the Windows event log. One behaviour is
stricter: two jobs whose destinations are the same folder (or one inside the other) on the same disk
are now refused, because their backups would delete each other's files — if you have any, give each
job its own folder in the editor. The same folder on two different disks, for rotating disks, is
still fine.

### Fixed
- **Versions + "Accumulate" no longer lose files deleted from the source.** In a job that keeps
  versions without mirroring, a file deleted from the source was moved out of the backup into that
  day's version, and retention deleted it later for good. "Accumulate" now keeps it in the backup,
  as it always promised, including files on the "Force copy" list.
- **"Force copy" in jobs with versions no longer takes files out of the backup.** Before the forced
  pass, every file matching the list was set aside, even one deleted from the source or inside a
  folder you excluded later: the pass did not copy it back, and retention eventually deleted it.
  Now only files present in the source are set aside, and anything the pass did not rewrite is put
  back.
- **"Force copy" in smart mode recopies a file that was in use.** The file was left out of the pass,
  but its new fingerprint was saved as if it had been copied, so it was not copied again until it
  changed once more. Fingerprints are now saved only when the pass copied everything.
- **A slow answer from robocopy no longer switches off part of "Force copy".** RoboKeep asks robocopy
  once whether it supports the `/IM` option. Under heavy load the answer could take longer than the
  10 seconds allowed, and RoboKeep then assumed "no" until it was closed: files rewritten with the
  same date and size were silently skipped. It now waits up to 60 seconds, remembers only real
  answers, and if there is none it says so in the outcome and does not save the fingerprints.
- **More than 100 files that cannot be set aside no longer lose their previous copy.** Only the
  first 100 files in use were excluded from the mirror; the others were overwritten or deleted
  without keeping their previous copy, while the outcome said they were "left as they were". Now,
  past that limit (or past what fits on robocopy's command line), the backup stops, puts back the
  files it had already set aside, and says why.
- **File names robocopy cannot print no longer lose their previous copy.** Robocopy's console
  output cannot hold every character: an emoji or a letter of another alphabet came back as `?`,
  and many common characters were silently replaced by a similar one (the typographic apostrophe
  `’` that Word inserts became `'`, the dash `–` became `-`, `Ł` became `L`). In jobs with versions
  a changed file with such a name was taken for a new one (its previous copy was overwritten instead
  of kept in the version), and a file or folder deleted from the source was removed without being
  kept. The check before each versioned backup now reads robocopy's Unicode log, which has the exact
  names. If that log cannot be written, names with `?` are still matched on disk; if any name still
  cannot be found, the backup stops before touching anything and says why, instead of risking the
  previous copy.
- **One failing job no longer stops the others.** An unexpected error (a password that can no longer
  be decrypted, a folder that cannot be created) stopped "Run all" and the scheduled task at that
  job, leaving no log, no history entry and no email. Now that job is recorded as failed, with the
  error in its log, and the next jobs run.
- **The same job can no longer run twice at once.** Started from the window while its scheduled task
  was running, the two runs worked on the same versions folder at the same time. The second one now
  stops without touching anything ("already running"), and a job running in a scheduled task is no
  longer reported as "interrupted" when the window opens.
- **Two jobs can no longer work on the same backup folder.** The "one run at a time" lock was keyed
  by job name only: a job duplicated to get a second schedule, or a job renamed while its scheduled
  task was running, could work on the same versions folder at the same time. The lock now covers
  the destination folder too. Beyond running at the same time, two jobs whose destinations are the
  same folder (or one inside the other) on the same disk would delete or version each other's
  files: the job editor and the wizard now refuse such a destination and say which job uses it, an
  imported configuration with such jobs shows a warning, and those jobs are refused when they
  start. Rotating disks still works: the same folder on two different disks is allowed, because
  each job is tied to its own disk and the one whose disk is not plugged in is skipped.
  Jobs can no longer be edited or deleted while an operation is running, and a run always uses the
  job as it was when it started.
- **Disk warnings now belong to the right disk.** Windows logs disk errors by disk number and drive
  letter, so when two disks took turns on the same letter, the errors of one were shown as warnings
  for the other. RoboKeep now checks which physical disk had that number when each error was
  logged (Windows records every connection, with the signature written on the disk itself) and
  only shows the errors of the disk that is plugged in now. When that information is missing, the
  error is still shown.
- A scheduled backup is no longer skipped as "already running" when the window happened to be
  checking for interrupted runs at that very moment.
- **Configuration, history and version lists are written all-or-nothing.** A crash or power loss
  while saving `config.json` could leave a truncated file that prevented RoboKeep from starting.
  Every state file is now written to a temporary file and swapped in only when complete.
- **Restore never leaves a half-copied file** with the right name after a disk-full or read error,
  and ignores entries in a version list that point outside the backup (including names that
  Windows reads as "..", such as ".. ").
- **Restore no longer gives back today's file for a folder whose name starts with a space.** A
  folder like " Important" (the space puts it first in the list) lost its leading space during
  restore: the copy kept in the version was not found, and the restore silently returned the
  current content, reporting success.
- **Restore and backup no longer work on the same destination at the same time.** A restore
  prepared or copied while a backup was changing the destination could get today's content with
  the chosen date, or miss files the backup had just set aside, without saying so. Restore now
  waits for the backup to finish (and a backup that starts during a restore is skipped), checks
  each file just before copying it, and says when an interrupted backup set aside files it cannot
  see yet.
- **Restore no longer writes into another job's backup folder.** It was refused only for the job's
  own backup; restored into another job's backup, the files would have been taken for extras at
  that job's next run and left the backup.
- **A backup no longer disconnects your own network drive.** If the share was already open or
  mapped, the job used that connection and then closed it (and could remove the mapping). Now it
  only closes a connection it opened itself.
- A version whose deletion was interrupted no longer shows up as a restore point with no files, and
  leftover lists of interrupted runs are cleaned up.
- When the check before a mirror cannot count the deletions (an unreadable source file), the log
  and the email now say that the run went ahead without the safety threshold, for mirrors with and
  without versions (before, mirrors without versions said it only on screen). Nothing is said when
  the threshold is off.
- **A disk error already during that check now stops a mirror without versions**, as it already
  did with versions: before, the real mirror started anyway on a disk that had just failed.
- **A verification that fails for an unexpected reason** (source folder gone, network down) now
  leaves its log and a history entry, and stays due; before it was one line on screen.
- **A scheduled run skipped because the job was already running, or because its destination was
  busy, now leaves a history entry with that reason.** Every skip used to read "expected disk not
  connected".
- **A job refused because of its folders** (source and destination overlapping, or a destination
  shared with another job) now leaves a log, a history entry and an email, like a mirror stopped
  by the deletion threshold. A scheduled job in that state used to fail silently every night.
- The scheduled task (command line) now writes `crash.log` and ends with an error code if
  `config.json` cannot be read, instead of failing silently.
- **A running backup is no longer stopped by a stray key press.** While a job runs, the button that
  started it becomes "Cancel" and keeps the keyboard focus: a Space or Enter pressed later in the
  window stopped a long backup without the user noticing. Stopping now always asks for
  confirmation (default "No"), and "Run all" in the tray icon menu never stops anything: if
  something is already running it just opens the window.
- **A Windows notification that cannot be shown no longer turns a successful backup into an error.**
  When Windows refused the end-of-job notification, the job showed "Show notification failed" as
  its error. The log now just says the notification was not shown, and the backup result stands.

### Added
- **"I checked, run" in the pre-run checks.** Disk errors in the Windows event log stay there for
  days, and the same episode, already looked into, was reported before every backup. The new
  button marks the errors shown as checked, for that disk: they are no longer reported, newer
  errors are. The disk health panel and the logs still count them as "already checked".

### Downloads
- **`RoboKeep-1.10.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.10.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.9.0] - 2026-09-30 — Restore, versions on every disk, safer mirrors

This release closes the two most likely ways of losing data with RoboKeep and makes getting data
back as easy as backing it up. A mirror that would empty the destination now stops and asks; your
backup disks carry a copy of the configuration; versions work the same way on every disk (NTFS,
exFAT, FAT32, network) and show at a glance what each backup changed; and a guided **Restore**
puts a file, a folder or the whole job back as it was on a date. Backups made by earlier versions
with dated folders at the destination root are left untouched but are no longer managed: start the
versioned jobs on an empty destination.

### Added
- **Restore: put a file, a folder or the whole job back as it was on a date.** Until now getting
  something back meant opening a dated folder in File Explorer and copying by hand — and a version
  folder holds only *what changed that day*, which is not the same thing as *how it was that day*.
  The new **Restore...** window (toolbar, and from *Versions...* with the chosen date already
  selected) does the reconstruction for you: pick a point in time — or **Now** — and it rebuilds the
  whole tree, taking changed and deleted files from the version folders, everything untouched from
  `current`, and leaving out what did not exist yet. Every point reads **"Before the backup of …"**:
  a version folder holds what that backup replaced or deleted — the state before it — so every
  folder, including the oldest, is reachable and a file deleted from the source can always be got
  back. Tick a file,
  a folder (everything beneath it comes along, including branches you never opened, and you can
  untick an exception inside), or everything with the box at the top of the list; for a past backup,
  "Show only the files that backup changed or deleted" narrows the tree to them; a search box filters
  by name. Files land in a folder **you** choose, keeping their last-modified date, with the empty
  folders of that date recreated. Nothing is ever overwritten and the job's source is refused as a
  target — restoring over today's files in one click, with no way back, is exactly the accident a
  backup program should not make easy; a file already there, or one that cannot be read, is listed
  at the end with its reason instead of stopping the rest. Progress bar, cancel, and **Open folder**
  when it is done. New guide chapter *Restoring*.
- **Versions now work on every disk, the same way everywhere.** exFAT or FAT32 sticks — how most
  external drives come from the factory — network shares and NTFS disks alike: the backup lives in
  a **`current`** folder and each **`versions\<date>\`** folder holds **only the files that backup
  replaced or deleted**, beside a small `<date>.manifest.json` recording what changed, was deleted
  and was added. It is the model of Windows File History and `rsync --backup-dir`: ordinary files
  you can open in File Explorer, no archive to extract, and one same-disk move per changed file —
  nothing at all for untouched ones, which is gentle on a mechanical disk. Nothing to configure,
  and the pre-run check no longer warns "no versions here" — because there are. Folders already at
  the root of a destination that RoboKeep does not recognise as a copy of the source (dated folders
  included) are neither moved nor deleted: the mirror only ever works inside `current`, and the log
  says why they were left alone. An existing plain copy is adopted into `current` with an instant
  same-disk move. Integrity verification checks `current`, the real backup, and
  **"keep N versions" counts N real versions**: a backup that only added files has no earlier state
  to keep, so it leaves a note rather than an empty folder — otherwise a few days of pure additions
  would push out the one version that still held the only copy of a deleted file. A run that fails
  or is cancelled halfway loses nothing either: the files already set aside are the only copy of
  anything deleted from the source, so that version is kept as a real — if incomplete — version
  instead of being discarded, and a folder left behind by an interrupted run is recovered by the
  next one rather than swept away. A file that is open in another program cannot be moved aside, so
  it is **left exactly as it was** and skipped by this run rather than overwritten with no previous
  copy kept; the log, the summary and the email name it, and the next backup retries — including
  files on the *Force copy* list, because a job's exclusions now apply to the force-copy pass too,
  where "don't touch this" rightly beats "always recopy this". In a job with versions, files on
  the *Force copy* list are now recopied even when nothing else changed (before, a run with no other
  change stopped at "already up to date" and never refreshed them), with their previous copy set
  aside in the version; a forced file that turns out identical to the new copy is not kept, so a
  nightly force-copy does not fill every retention slot with duplicates. A forced file held open by
  another program is named in the outcome instead of being silently left stale.
  Turning versions **off** for a job whose destination still holds them (`current` and `versions`)
  is refused, even in Preview: a plain mirror on that folder would delete the whole version history
  as extra files. The job says so and asks you to turn versions back on, or to pick another
  destination.
- **A mirror that would wipe out the destination now stops and asks first.** Before a mirror job
  runs, RoboKeep counts — without touching anything — how many files it would delete in the
  destination; if that reaches the job's threshold (**20 %** by default, in the job editor, 0 to
  switch it off) the run does not start. Started from the window, it asks for confirmation with
  the numbers in plain sight ("would delete 1812 files out of 2014, 90 %"); started from a
  scheduled task or the command line, it stops and reports **"BLOCKED: too many deletions"** in the
  log, in the result email and on the job's row. This is how data usually gets lost to a mirror —
  a source folder moved or renamed, a network drive that did not mount and looks empty, ransomware
  — and now the copy stays where it is. Jobs with versions reuse the check the versioning already
  does, so they cost nothing extra, and they word it for what it is: the files would leave the
  current backup and stay in that backup's version for as long as retention keeps it, not vanish
  at once. Below 20 files the threshold never triggers, and Preview never
  blocks (it just says you would be over).
- **Your backup disks now carry your configuration too.** After every successful backup RoboKeep
  writes a **`RoboKeep-config`** folder in the root of the destination disk (`E:\RoboKeep-config`)
  with `config.json` — jobs, exclusions, schedules, settings and email, the same format as *Export
  configuration* — and a bilingual `LEGGIMI.txt` saying what it is, which PC it came from, when, and
  how to restore it. If the PC dies, the disk you have in your hands holds the files **and** the
  jobs: install RoboKeep, *Settings → Import configuration*, done. One copy per disk, rewritten at
  every run; network destinations are skipped; no mirror can delete it (it lives outside the job
  folders, and a job whose destination is the disk root excludes it); passwords are left out (they
  could not be decrypted on another PC anyway), so you re-enter those once. Best-effort: a failed
  copy is one line in the log, never a failed backup. New checkbox in **Settings → General**, on by
  default, next to *Export/Import configuration*, which moved here from the Scheduling tab.

- **A full backup disk now says so, and can make room by itself.** When a backup stops for lack of
  space, the job no longer reports a bare error code: it says **"Disk full"**, and the log, the
  warning tooltip and the email name the disk, how many versions the job has and **how much they
  take up** (it says *n/a* rather than guess, if the count cannot be finished). And a new checkbox in **Settings → Reliability**, *"When the backup disk
  is full, delete the oldest versions to make room (never the latest)"*, lets RoboKeep free space on
  its own: before a backup with versions, if free space is below the **Minimum free space** threshold
  it deletes that job's oldest version, rechecks the space and keeps going until it is back above the
  threshold or only the most recent version is left, which is never touched (nor, ever, the backup
  in `current`). Every deletion is one line in the log, with the version removed and how much it freed. The
  checkbox is **off by default**: deleting to make room is your decision. The threshold's default
  rises from 1 GB to **10 GB**, so both the warning and the cleanup act before the disk is truly
  full: if you had left the old 1 GB default untouched it becomes 10 GB the first time this version
  reads your configuration, while a value you set yourself is kept as it is.

### Changed
- **Versions no longer use NTFS hard links.** Each version folder holds only the files that backup
  replaced or deleted, with a list of what changed; the full tree lives in `current`. This works on
  every disk. Backups made by earlier versions with dated folders at the destination root are left
  untouched but are no longer managed.

### Fixed
- **A job can no longer have the source as its destination.** The editor and the wizard accepted
  a destination equal to the source or inside it (or a source inside the destination); only the
  mirror deletion threshold stopped the first run. Now Save and the wizard's Next refuse it with an
  explanation, and a job saved that way before (or edited by hand in `config.json`) does not run.
- Wizard, step 2: the "very large files" and "keep previous versions" boxes are now aligned with
  the mirror/accumulate choices instead of being indented as if they belonged to "Accumulate".

### Downloads
- **`RoboKeep-1.9.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.9.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.8.2] - 2026-09-24 — Scheduled tasks window, responsive start

### Added
- **You can now see and remove RoboKeep's Windows scheduled tasks.** A new **Scheduled tasks**
  button in the main toolbar lists only the tasks RoboKeep created, with the job each one belongs
  to, the next and last run with its result, and the registered command. Tasks left **orphaned** —
  the job is gone, or the command starts another copy of RoboKeep — are highlighted and can be
  deleted from the window; until now they kept firing at night with no way to find them from the
  app. Deleting the task of an existing job removes that job's schedule, so editor and Windows
  stay in step. The reverse is covered too: if a scheduled job has lost its task (deleted from
  Task Scheduler or by another copy), RoboKeep asks at startup whether to recreate it or drop
  the schedule. Nothing is edited here: the schedule still lives in the job editor.

### Fixed
- **The window no longer freezes ("not responding") when you start a job.** The pre-run checks
  read the Windows event log for source and destination, which can take several seconds on a
  large log, and they ran on the UI thread before the first log line appeared. They now run in
  the background with a "Running pre-run checks…" status, and the event-log reading is cached for
  two minutes so the same disk isn't queried twice per job (once by the checks, once by the run).

### Downloads
- **`RoboKeep-1.8.2-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.8.2-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.8.1] - 2026-09-23 — Job editor crash fix

### Fixed
- **The job editor could close the whole app on Save.** Save checks the destination in the
  background (up to 8 s on a slow external disk); pressing Save again, Cancel or the X during that
  wait made the first Save touch a window that was already closed, and the unhandled error
  killed RoboKeep with everything unsaved. Save now ignores repeated clicks and does nothing if
  the editor was closed meanwhile.
- **Unexpected errors no longer close the app silently.** They are written to `crash.log` in the
  data folder (`%APPDATA%\RoboKeep`, or the app folder in portable mode) with date, version and
  full details, and a message tells you what happened while RoboKeep stays open.

### Downloads
- **`RoboKeep-1.8.1-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.8.1-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.8.0] - 2026-09-23 — Disk health, update check, simpler wizard

This release builds on the hardware-safety work of 1.7: RoboKeep can now read every disk's SMART
and tell you, in plain words, whether it is healthy — the early warning that the event log gives
too late. It also learns to tell you when a newer version exists (if you allow it), makes the
wizard ask only what matters, and stops recopying everything when you turn versions on for an
existing job.

### Added
- **Optional update check.** On first start RoboKeep asks whether it may check GitHub for a
  newer version (one HTTPS request at startup, at most once a day, no data of yours). When one
  exists, a banner offers *What's new*, *Download* (the right package for your install, into
  Downloads, size-verified) and *Ignore*. You replace the files yourself; RoboKeep
  never updates itself. Settings has the switch and a *Check now* button.
- **Disk health window.** One click reads every disk's SMART (NVMe without prompts; SATA/USB
  through a one-time administrator prompt, the only way through USB enclosures) and gives a
  plain-language verdict — Good, Caution, Danger — with the handful of values that matter
  (reallocated, pending and uncorrectable sectors, link CRC errors, temperature, hours; spare,
  wear and media errors for NVMe), each explained. Read-only; nothing is written or tested.

### Changed
- **Monthly schedules can run on the last day of the month.** A fixed day 29-31 only fires in
  months that have it (the 31st: seven times a year); the new **Last day of the month** option, in
  the editor and in the wizard, fires on the 28th/29th/30th/31st as appropriate.
- **The wizard is simpler and asks what matters.** The "disk type" step is gone (the disk type is
  detected at run time since 1.7); instead it asks whether to keep previous versions and how many,
  and when to run automatically (daily, weekly or monthly, with day and time), like the editor.
- **Turning versions on for an existing job no longer recopies everything.** The plain copy
  already in the destination is adopted as the first version (moved into a dated folder, an
  instant same-disk rename), so the first versioned run copies only what changed and no loose
  duplicate is left behind.
- **A cancelled job still leaves a log** with what was done up to the interruption, and a
  "cancelled" entry in the history that opens it.
- **The wizard asks for network credentials when it sees a share.** If the source or destination
  is a UNC path, the last step asks for user and password, saves the credential (DPAPI-encrypted)
  and assigns it to the job; an existing credential for that server is reused without asking.
- **The wizard saves the job as soon as it finishes** and selects it in the list; it no longer
  opens the editor afterwards (use Edit if you want to fine-tune). Before, the job was only
  created by the editor's Save, so leaving the editor lost the job you had just set up.
- **New jobs now keep 10 versions by default** (was 30 in 1.7.0), in the editor and in the wizard
  alike; the wizard also lets you type the number. Saved jobs keep their own value.
- **A disk rested after a hardware error stays rested across sessions** — scheduled backups
  included — until you click the new **Re-enable disks** button (shown only when needed) or 7
  days pass. Disks are tracked by volume identity, not letter; a job skipped because its disk is
  rested is reported as "Not run", not as "interrupted".
- **Hardware errors have their own health state**: a dedicated icon and tooltip in the job list
  (with the error detail), their own count in the warning banner, and a result email titled
  "HARDWARE ERROR" that leads with what happened and what to check. Only one email per episode is
  sent, not one per skipped job per night.
- **A hardware error found during integrity verification now marks the job** with the hardware
  health state (icon, tooltip with the detail) and fails the scheduled task, instead of leaving the
  job "OK" with the failure buried in the verification log.
- **Disk-health warnings from the Windows event log now reach you by email** — once per new
  event, and even when the backup itself succeeded (with "only on error" enabled): they are the
  early warning that precedes a failure. Previews never send email.

### Fixed
- Tests that change the process language now run in an isolated, non-parallel collection: the
  intermittent CI failure that broke the first v1.7.0 release attempt can't recur.
- Guide chapter 08 and `config/config.example.json` brought up to date (the example was missing
  every field added since 1.0).

### Docs
- `ANALISI.md` now covers v1.5–v1.7 and the engineering decisions behind the hardware-safety work.

### Downloads
- **`RoboKeep-1.8.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.8.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.7.0] - 2026-09-21 — Hardware safety of the backup media

This release puts the physical health of your disks first. It grew out of a real incident: an
external backup disk whose USB enclosure kept dropping out mid-write, leaving half-written sectors
and a damaged file system — while RoboKeep made things worse by hammering the disk with eight
threads, carrying on for hours over hundreds of read errors, and giving no warning during the month
in which Windows was already logging the symptoms. Every one of those behaviours is fixed here.

### Changed
- **A hardware error now stops the job at once.** When a disk — or its cable/enclosure — reports a
  physical error (data error/CRC, sector not found, I/O device error), RoboKeep **kills robocopy at
  the first such line**, before it retries and moves on to thousands of other files, and marks the
  job as failed with a clear "hardware error" status and actionable advice (check cable and power
  first, then SMART). The same applies to the hard-link clone and cleanup of versioned jobs and to
  the integrity verification. This **reverses the 1.6.0 behaviour** of skipping an unreadable file
  in the previous snapshot and carrying on: writing a whole backup onto a disk that has just
  reported a physical error is the wrong call. Files that can't be linked for ordinary reasons
  (locked, permissions) are still skipped and recopied.
- **A faulted disk is left alone for the rest of the session.** After a hardware error, the
  remaining jobs of the same run (`--run-all`, or a batch from the window) that use that disk are
  not started and are reported as failed.
- **Disk-error wording no longer blames the disk alone**: on external disks the same errors often
  come from a bad cable, USB enclosure or power supply, and the message now says so.
- **Versioning no longer creates a snapshot identical to the previous one.** Before cloning,
  RoboKeep runs a read-only preview against the latest snapshot; if nothing changed — no file or
  folder to copy, nothing to remove — it skips the new snapshot, says so in the log, and reports
  the job as successful and up to date. Creating a snapshot writes one metadata entry per file,
  changed or not (and deletes as many when retention later removes it): on a mechanical disk that
  is the heaviest workload in the whole program, and it is now paid only when there is something
  to version.
- **Integrity verification is periodic, not after every backup.** A new per-job setting, *verify
  every N days* (default **7**, `0` = after every backup), spaces out the full re-read of source
  and destination. **This also applies to existing jobs that had verification enabled**: they move
  from every run to weekly; set `0` to keep the old behaviour. A manual verification counts
  towards the interval.
- **New jobs keep 30 versions by default** instead of an unlimited number. Jobs already saved keep
  their own value — including unlimited — so no existing version is deleted behind your back.
- **The age-based retention never deletes the most recent snapshot**, which is the current backup
  even when the source hasn't changed for longer than the age limit.

### Fixed
- **Force copy actually recopies changed files again.** Recent Windows builds of robocopy classify
  a file rewritten with the same size and date — exactly what Force copy exists for — as
  "modified" and skip it despite `/IS /IT`, so the forced pass silently copied nothing. RoboKeep
  now adds `/IM` when the installed robocopy supports it.
- **Force copy no longer rewrites history in versioned jobs.** The forced pass overwrites in place;
  on a file still hard-linked to older snapshots that would have changed every previous version
  too. Those files are now unlinked from the new snapshot first, so robocopy recreates them.
- The "unlimited" hard-link clone could hit NTFS's limit of 1023 links per file; the new default
  retention keeps new jobs well below it.

### Added
- **"Log folder" button** in the log panel of the main window: opens the saved logs in Explorer
  with the most recent day selected. Logs live in the data folder (`%APPDATA%\RoboKeep\logs`), not
  next to the executable, so without a button they were hard to find.
- **History opens logs in Notepad** instead of the built-in dark viewer: search, copy and save
  work, and the history window is no longer blocked while a log is open. Since logs are archived
  as `.zip`, a throwaway plain copy is extracted first (and cleaned up the next day); the built-in
  viewer remains as a fallback.
- **Verifications have their own log.** Every integrity verification — automatic or manual — now
  saves a log of its own (`<date>-<job>-verify.log`), linked to its entry in the history, with the
  outcome and the full list of differing files; before, a verification left no file at all and
  its history entry had nothing to open. A verification interrupted by a hardware error is
  recorded as failed and does not count as "done" for the periodic schedule. The backup's own log
  now also records when the verification was not due that day.
- **Early warning from the Windows event log.** A USB disk's SMART data can't be read without
  administrator rights (and Windows, without them, reports even a disk with pending sectors as
  healthy), so RoboKeep reads the System event log instead: bad blocks, I/O errors and lost writes
  logged for the source or destination disk in the last 14 days are shown in the pre-run checks
  and, for scheduled backups, at the end of the job log. It warns, it doesn't block: the log names
  disks by letter and number, not by identity. New dependency: `System.Diagnostics.EventLog`.
- **The PC stays awake while a backup or verification runs.** RoboKeep holds a Windows power
  request for the duration of the work, so automatic sleep can't cut power to a USB disk in the
  middle of a write. (Closing the lid or pressing the sleep button still sleeps the PC.)
- **Automatic thread cap on mechanical disks.** RoboKeep asks Windows what kind of media sits
  behind source and destination; when either is a mechanical disk — or a USB disk that can't be
  identified and doesn't support TRIM — copy threads are capped at 2 whatever the job says, and the
  log notes it. SSDs and network paths are unaffected.

### Downloads
- **`RoboKeep-1.7.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.7.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.6.0] - 2026-07-23 — In-app guide & versioning resilience

### Added
- **Built-in guide** — a browsable manual right inside the app, opened from the **Guide** button
  in the toolbar or with **F1**. Chapters on the left, content on the right, previous/next
  navigation at the bottom; the window is modeless, so you can follow it while you work. 17
  chapters in **Italian and English** (other app languages fall back to English), covering
  installation, the job editor, mirror vs accumulate, versions, open-file copying, integrity
  verification, scheduling, disk rotation, network backups, history, notifications, settings, the
  command line, troubleshooting, and privacy. Rendered natively — no new dependencies. The
  chapters also live in the repo under `docs/guide/`.

### Changed
- **Versioning is now resilient to a bad file in the previous snapshot.** If cloning the previous
  version via hard-links hits an unreadable file (e.g. a bad sector on the destination disk),
  RoboKeep now **skips that file and continues** — it gets recopied fresh from the source by the
  ensuing robocopy pass — instead of failing the whole job. The skipped files are logged, with a
  count summary.
- **Clearer disk-error messages.** A read failure that means a likely **bad sector** (cyclic
  redundancy check and similar) is now reported as such, pointing you to check the destination
  disk's health — instead of a cryptic "data error (cyclic redundancy check)".
- Guide note: on **mechanical destination disks**, keep the multi-thread count low (2-4); a high
  count only helps on SSDs.

### Downloads
- **`RoboKeep-1.6.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.6.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.5.1] - 2026-07-18

A small follow-up to 1.5.0, driven by field feedback and housekeeping.

### Fixed
- The job editor no longer hides the disk row when a job's destination points at a local disk
  that isn't currently connected. It now shows a clear "this destination's disk isn't connected"
  note, so changing the destination toward an unplugged disk can no longer silently leave the job
  unprotected.

### Changed
- CI and release GitHub Actions bumped to their Node.js 24 versions (`checkout` v5, `setup-dotnet`
  v6, `ghaction-virustotal` v5, `action-gh-release` v3), clearing the Node.js 20 deprecation
  warnings. Inputs and outputs used by the workflow were verified unchanged first.

### Docs
- Added **Spanish, French, and German** READMEs, all cross-linked with the English and Italian
  ones. Every README now leads with the disk-rotation safety feature and carries a short note
  inviting native-speaker translation fixes via pull request.

## [1.5.0] - 2026-07-18 — Disk rotation safety

RoboKeep now identifies a backup disk by its volume, not its drive letter, so it can tell two
external disks apart even when Windows gives them the same letter — and refuses to run a mirror
job on the wrong disk.

### Added
- **Disk rotation protection** — a job can be tied to a specific disk by its volume identity (a
  permanent id assigned at format, independent of the drive letter). Before running, RoboKeep
  checks the connected disk: if it is the wrong one — or if the expected disk is not connected
  at all — the job is **skipped without touching anything** (no lock, no UAC prompt, no
  robocopy). This closes a real data-loss path: two external disks sharing the same letter
  (`E:`) with the same destination paths, where a `/MIR` job on the wrong disk would delete the
  other disk's contents.
- **"Skipped" as a third outcome** — a skipped job is neither success nor failure: no error, no
  error email, exit code `0` from the command line (so the nightly scheduled task stops
  reporting a false failure), its own entry in the run history, and a log line naming the
  expected and connected disks.
- **Neutral "waiting" state** — a protected job whose disk is unplugged shows a grey hourglass
  ("Disk resting for N days") instead of the amber "overdue" alarm, and drops out of the
  warning banner: a disk you deliberately keep unplugged is not a problem. A safety net still
  raises the real alarm past 90 days (a truly forgotten disk).
- **Disk row in the job editor** — shows which disk a job is tied to, offers **Protect with
  this disk** for unprotected jobs, and **Use this disk** (with a warning) when a different disk
  is connected. Hidden for network destinations, which have no removable volume.
- **Automatic refresh on disk connect/disconnect** — health icons update on their own the
  moment you plug or unplug a disk, no manual refresh needed.
- **Unsaved-changes prompt** — closing the job editor with the window's ✕ after making changes
  asks for confirmation; only when something actually changed, and only for the ✕ (Save and
  Cancel are explicit choices).

### Fixed
- The hard-link support check no longer blocks saving a versioned job when it merely times out:
  a slow external disk taking more than a few seconds to answer is treated as "unknown", not
  "unsupported". Only a definite "not supported" blocks; at run time versioning keeps its usual
  graceful fallback to a normal copy.

### Changed
- The disk association can only be written when a job is new or when its destination changes,
  never on a plain save — so opening the editor with the wrong disk inserted and saving an
  unrelated change cannot silently re-tie the job to the wrong disk. An explicit **Use this
  disk** button is the only way to reassociate without changing the destination.
- Network destinations are always exempt from the disk check (they have no removable volume),
  regardless of any stored id.
- Test suite extended from 243 to 296 tests.

### Downloads
- **`RoboKeep-1.5.0-win-x64-selfcontained.zip`** — bundles .NET 10: extract and run, nothing to install.
- **`RoboKeep-1.5.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.4.1] - 2026-07-05

A hygiene and security patch driven by a full code and privacy audit.

### Security
- Shadow copy IDs are now validated as GUIDs before being used in any WMI query run by the
  elevated VSS helper (closes a WQL-injection path from user-writable files).
- New configurations default to **TLS on** and port 587 for email reports.
- Job names can no longer contain double quotes (they would break the scheduled task command line).

### Fixed
- The **Versions...** window now orders snapshots by date (it ordered by string).
- Three log messages that always appeared in Italian are now localized in all 5 languages.

### Changed
- Job cloning in the editor is now serialization-based with a reflection safety-net test: a
  future job property can no longer be silently lost on edit.
- Removed ~90 lines of dead code; test suite extended from 225 to 243 tests (5-language key
  parity, editor combo/enum couplings, clone completeness).
- New **Privacy** section in the README and a THIRD-PARTY-NOTICES file with dependency
  attributions.

### Downloads
- **`RoboKeep-1.4.1-win-x64-selfcontained.zip`** — bundles **.NET 10.0.9**: extract and run, nothing to install.
- **`RoboKeep-1.4.1-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.4.0] - 2026-07-05 — Operations & integrity

### Added
- **Per-job scheduling** — each job can have its own Windows scheduled task (daily, weekly,
  or monthly at a chosen time), managed from the job editor and kept in sync on save, rename,
  delete, and config import. Tasks are registered via language-neutral XML, so weekday names
  work on any Windows language.
- **Run history with in-app log viewer** — every backup and every integrity check is recorded
  (up to 500 entries); the new **History** window lists them with per-job filtering, and a
  double-click opens the archived log right inside the app (read straight from the zip).
- **Integrity verification** — a **Verify** button compares source and copy file-by-file with
  SHA-256 hashes: mathematical certainty the backup is intact. Smart about false alarms: files
  edited *after* the backup are reported separately, not as corruption; job exclusions are
  honored; versioned jobs verify their latest snapshot. An optional per-job setting runs the
  check automatically after every backup.
- **Copy throttling** — an optional per-job slow-down (`/IPG`) for network backups; when
  active the job runs single-stream so the limit stays predictable.
- **Configuration export/import** — back up or move your whole configuration from Settings;
  import validates first, saves an automatic backup of the current config, and re-syncs all
  scheduled tasks (removing those of jobs that no longer exist).

### Fixed
- Health icons now update as each job finishes during "Run all", not only at the end of the
  whole batch; a job that is currently running is never flagged as "interrupted".
- The toolbar wraps to a second row on narrow windows instead of hiding buttons.
- Run history is safe against concurrent RoboKeep processes (window + scheduled tasks) via a
  cross-process lock.

### Downloads
- **`RoboKeep-1.4.0-win-x64-selfcontained.zip`** — bundles **.NET 10.0.9**: extract and run, nothing to install.
- **`RoboKeep-1.4.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.3.0] - 2026-07-04 — Open files (VSS)

### Added
- **Copy open/locked files (VSS)** — opt-in per job: RoboKeep creates a Volume Shadow Copy
  snapshot of the source volume before copying, so files in use (Outlook PST, databases,
  encrypted containers) are copied intact. One UAC confirmation per run; requires the source
  on a local NTFS volume. Works together with versioning.
- **Never blocks the backup** — if the snapshot cannot be created (UAC denied, unsupported
  volume, any unexpected error), the job continues as a normal copy with a clear `[vss]`
  warning in the log; files in use are simply skipped, as before.
- **Wizard question** — the new-job wizard asks whether files stay open during the backup
  and enables VSS accordingly.
- **Eligibility warnings** — at save time and in the pre-run checks when the source cannot
  use VSS (network path or non-NTFS volume).
- **Per-job health icon** — problematic jobs now show a warning icon on their row (red =
  failed, amber = not run for too long, orange = was running at last shutdown) with a
  tooltip explaining the issue; the alert banner is now a compact one-line summary.
- **Interrupted-run detection** — a per-job lock file detects runs cut short by a crash or
  forced shutdown and flags the job as "check before starting".

### Fixed
- Orphaned VSS snapshots from crashed runs are tracked in a PID-stamped ledger and removed
  at the next VSS run; concurrent RoboKeep processes (window + scheduled task) can no longer
  delete each other's live snapshots; the elevated helper cleans up on its own if the app dies.

### Downloads
- **`RoboKeep-1.3.0-win-x64-selfcontained.zip`** — bundles **.NET 10.0.9**: extract and run, nothing to install.
- **`RoboKeep-1.3.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.2.1] - 2026-07-01

### Fixed
- **Long paths in versioned backups.** Files whose full path exceeds the historical 260-character limit
  (`MAX_PATH`) made the hard-link clone fail with `CreateHardLink (Win32 3)`. Our direct Win32 calls
  (hard-link creation and read-only-safe delete) now use the `\\?\` extended-length prefix, so long
  paths work.
- **UI no longer freezes during a versioned run.** The hard-link clone and cleanup ran on the UI thread,
  freezing the window on large folders; they now run on a background thread.
- **Interrupted versioned runs no longer leave orphaned `.inprogress` folders.** If a run is cut short
  (app closed, crash, power loss) after copying but before finalizing, its incomplete `.inprogress`
  snapshot used to linger forever — later runs never cleaned it up (they use a different timestamp, and
  retention ignores `.inprogress`). Now each versioned run first removes any leftover `.inprogress` from
  a previous interrupted run (using the read-only-safe delete, so surviving snapshots keep their attributes).

## [1.2.0] - 2026-06-30 — Versioning

### Added
- **Dated snapshots (versioning)** — opt-in per job: every backup becomes a dated folder
  (`YYYY-MM-DD_HHmmss`) on a local NTFS destination. Unchanged files are stored as hard-links
  (no disk duplication); changed files are copied fresh, and previous versions stay intact.
- **Retention** — keep the last *N* snapshots and/or drop snapshots older than a maximum age (days).
- **Browse & restore** — a **Versions…** button lists a job's snapshots and opens any of them in File
  Explorer (the most recent is pre-selected).
- **Destination suitability checks** — at save time and before a run, RoboKeep warns when the
  destination cannot keep versions (no hard-link support, e.g. exFAT or network shares) and falls back
  to a simple mirror instead of silently failing.
- **Summary: extra folders** — the run recap now counts extra folders too, grouped by kind
  (folders: copied / failed / extra, then files: copied / unchanged / extra / failed).

### Fixed
- Retention and cleanup no longer fail on read-only files, and the **ReadOnly attribute is preserved**
  on surviving snapshots (deletion uses POSIX semantics with `IGNORE_READONLY_ATTRIBUTE`, so it removes
  the directory entry without touching the shared inode).
- Column-header sorting now **physically reorders** the job list, so manual drag-and-drop reordering
  stays consistent with what's shown; the sort arrow clears after a manual move.
- Editing a versioned job no longer drops its versioning settings.

### Downloads
- **`RoboKeep-1.2.0-win-x64-selfcontained.zip`** — bundles **.NET 10.0.9**: extract and run, nothing to install.
- **`RoboKeep-1.2.0-win-x64-framework-dependent.zip`** — smaller; requires the
  [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0).

## [1.1.0] - 2026-06-28 — Reliability foundations

### Added
- **Stable data folder** — configuration, results and logs now live in `%APPDATA%\RoboKeep` (per-user;
  survives updates/cleanups). Portable mode via an empty `portable.flag` next to the exe. Existing
  configuration is migrated automatically.
- **Stale/failed backup alert** — a banner and colored rows flag jobs that failed or haven't run for too long.
- **Pre-run checks** — warns if the destination is unreachable or low on free space (Run anyway / Cancel);
  previews are never blocked.
- **Toast notifications + system tray** — toast on job completion and on start-in-tray; minimize/close to
  tray, tray menu (Open / Run all / Exit), start minimized.
- New reliability/notification settings, plus UI refinements (row selection/hover, full-height log).

## [1.0.0] - 2026-06-27 — First release

### Added
- A modern GUI for `robocopy`: simple, transparent, reliable backup and mirroring on Windows.
- Job management (source/destination, mirror, multithread, exclusions, retries), real-time log,
  dry-run preview, log archiving, scheduling and email notifications.

[1.4.1]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.4.1
[1.4.0]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.4.0
[1.3.0]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.3.0
[1.2.1]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.2.1
[1.2.0]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.2.0
[1.1.0]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.1.0
[1.0.0]: https://github.com/robisera-ai/RoboKeep/releases/tag/v1.0.0
