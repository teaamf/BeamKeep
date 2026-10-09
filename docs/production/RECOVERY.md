# Recover a local save

After an interrupted save, open BeamKeep's browser popup and choose **Check last save**. BeamKeep sends only the last operation ID to its Windows host. It does not keep or resend the passage. This works after a service-worker restart within the same browser session; closing/restarting the browser clears that session's last-operation shortcut.

- **Verified locally:** the original write was flushed, read back and recorded. This historical receipt does not claim that a later edit preserved the passage or that cloud sync uploaded it.
- **Rejected before writing:** fix the destination, then select the passage again. BeamKeep creates a new operation ID for this explicit action.
- **Partial or unknown:** inspect the destination. A temporary busy/unreadable journal can remain unknown; checking the receipt again is safe. Capturing the same text again is a new delivery and can duplicate content, so inspect first.

An unsupported or failed receipt query remains **unknown**. The absence of a reply or journal record is never proof that a previous capture failed.

The native host writes metadata-only records under `%LOCALAPPDATA%\BeamKeep\operations-v1`. It records an intent before entering any destination adapter and terminal evidence before responding. Both records are authenticated; terminal authentication binds the original intent. Request fingerprints use HMAC, with a random key protected for the current Windows user by DPAPI. No passage, title, URL, note body or absolute note path is stored there. The journal's directory and files use the local guarded-NTFS policy, rejecting links and aliases.

Records and legacy `append-operations` reservations must be retained with the settings. Deleting, restoring an older copy or replacing trusted state can remove replay protection. Same-ID changed content/source/destination is rejected; an incomplete record cannot authorize another write. Existing alpha notes created before this journal do not acquire retroactive global replay history.

The journal stops new delivery at 50,000 operations instead of growing without limit. There is no safe automatic expiry/cleanup in this alpha: removing records could permit a repeat append after a user edits the note. Contact the maintainer before reaching this bound; do not delete recovery records to bypass it.

Setup stops with exit code 14, and changes nothing, when `operations-v1\segments\MANIFEST.json` exists but is not a sealed journal this version reads (journal v2). That happens when a newer BeamKeep wrote it, or when it is damaged. Install the newer version. Do not delete or edit the history to get past this check: an older host that cannot see sealed records would treat them as new operations. Installers built before this check (the 7 October alpha builds and earlier) do not have it, so do not reinstall them over a newer BeamKeep.

Windows process termination and lost native responses are tested. This is not physical power-loss, disk-full, active Obsidian editor or sync-provider qualification. Append modes remain experimental in those environments; new-note creation remains the initial promotion path. See [the actual wire contract](../SLICE_CONTRACT.md) and [release gates](RELEASE_GATES.md).

Microsoft documents the [current-user DPAPI protection boundary](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata); it does not protect against malware running as that same user. Microsoft requires current [.NET servicing updates](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core), including for the self-contained runtime shipped here.
