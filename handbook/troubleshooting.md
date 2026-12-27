# Troubleshooting

## "Open in NX" from Teamcenter fails: "UGII_BASE_DIR must be set"
Cause: likely the ECN AppsAnywhere package. Workaround: launch NX with the `fixNX.cmd` shortcut, then
open parts from NX **File > Open** (choose the Teamcenter tab). A real fix needs Purdue ECN.
User-level environment variables did not help. AppsAnywhere may not keep them between launches (unverified).

## Teamcenter rich client 13.1 closes on load (UNRESOLVED as of 2026-12-05)
Symptoms: NPE in getServerEntryStrings, nothing listening on localhost:7001, NX shows "server URL, null".
An earlier TCCS 2312 FMS_HOME crash was fixed by removing the TCCS package. Report new findings in an issue.

## WAVE links show "?"
The linked master must be loaded with the child. Keep the master loaded; check each new component's origin.

## NX ribbon tools missing
Run `NX_Tools.bat` from the tools folder; it sets UGII_USER_DIR (user level, no admin). Copy the tools
folder to a local path first; do not point it at a live synced Drive folder.

## Mac users
NX and Teamcenter run in a Windows session via AppsAnywhere and Parallels. Scripts run inside that session.
