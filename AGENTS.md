# Agent rules

## Never delete or destroy anything without asking first

Ask before every destructive action, and wait for an answer. This applies everywhere on this
machine, not just inside the repository, and it applies even when the thing being removed
looks like a cache, a temp file, or obviously broken state.

Destructive means any of these:

- deleting or overwriting files or directories
- killing or force-closing a running process, or closing an application the user has open
- resetting or clearing another application's state, database, queue, or settings
- `git reset --hard`, `git clean`, discarding uncommitted work, force-pushing, rewriting history
- uninstalling or downgrading anything

When you want to do one of these, say exactly what you intend to remove and why, then ask.
Do not bundle a deletion into a larger command and mention it afterwards.

```powershell
# BAD - deletes app state mid-diagnosis, reports it after the fact
Get-ChildItem "$env:APPDATA\SomeApp\cache" | Remove-Item -Force

# GOOD - report the finding, name the files, ask, then act on the answer
"Found 16 duplicate downloads totalling 4.8 GB in %APPDATA%\SomeApp\Templates.
 Clearing them would likely unblock the install. Want me to delete them?"
```

If the user approves a deletion, back up what you can first and tell them where the backup
is.

Read-only investigation never needs permission. Prefer it: listing, reading, searching, and
checking process state can usually identify a problem without changing anything.

### Why this is here

An agent cleared Unity Hub's download cache, queue database, and 16 duplicate template files
to unblock a stalled editor install, and killed the Hub process to do it - all without
asking. The diagnosis was correct and the files were recoverable, but that was not the
agent's call to make.
