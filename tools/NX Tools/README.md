# HSP NX Tools

Shared custom NX function commands (ribbon tools for placing and changing airfoils).
This is the version the team uses today from the shared Google Drive. It only works on Windows.
On Mac (Parallels), put this folder in your personal Documents folder and follow the same setup steps;
you must repeat this every time you start Parallels again.

## Set up Google Drive for Desktop
1. Install Google Drive for Desktop and finish its setup.
2. In Google Drive in the browser, click the three dots at the right end of the HSP folder (do not open
   it), choose **Organize**, then **Add shortcut**.

## Set up the NX commands
1. Close Teamcenter and NX if they are open.
2. In File Explorer, open the Google Drive letter drive, then **My Drive > HSP > HSP_NX**.
3. Run `NXTools.bat` and use the popup to add the tools. ("Add" sets the UGII_USER_DIR variable for your
   Windows account only; no admin rights needed. "Remove" undoes it.)
4. Reopen Teamcenter and NX. The HSP tools are now in the ribbon.

## Contents
- `NXTools.bat`: the setup popup (add or remove the tools)
- `application/`: `PlaceAirfoil.vb`, `ChangeAirfoilProfile.vb`, `PlaceAirfoilDlg.dlx`
- `startup/hsp_airfoil.rtb`: the ribbon definition

Note: the Drive README called the setup file `NXTools.dat`; the file is `NXTools.bat`.
