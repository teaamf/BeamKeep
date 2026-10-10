Unicode true
Name "BeamKeep alpha"
OutFile "${OUTPUT_FILE}"
InstallDir "$LOCALAPPDATA\Programs\BeamKeep"
RequestExecutionLevel user
SetCompressor /SOLID zlib
ShowInstDetails show
ShowUnInstDetails show
VIProductVersion "0.1.0.0"
VIAddVersionKey /LANG=1033 "ProductName" "BeamKeep"
VIAddVersionKey /LANG=1033 "ProductVersion" "0.1.0-alpha"
VIAddVersionKey /LANG=1033 "FileVersion" "0.1.0.0"
VIAddVersionKey /LANG=1033 "FileDescription" "BeamKeep per-user installer"
VIAddVersionKey /LANG=1033 "LegalCopyright" "BeamKeep contributors"

!include "LogicLib.nsh"
!include "MUI2.nsh"
!include "${UNINSTALL_FILES}"

!define PRODUCT_VERSION "0.1.0-alpha"
!define EXTENSION_ID "iciolpmonfkjkfafodibpelfhcjfphdg"
!define HOST_NAME "com.beamkeep.host"
; Smoke tests compile a variant against a fixture folder; releases always use the real one.
!ifndef BEAMKEEP_DATA_DIRECTORY
  !define BEAMKEEP_DATA_DIRECTORY "$LOCALAPPDATA\BeamKeep"
!endif
; The only sealed-journal manifest this release's host reads (journal compaction design section 6, option A).
!define JOURNAL_MANIFEST_PREFIX '{"journalVersion":2,'

Var OldInstallDirectory
Var ExistingManifest
Var InstallRootExisted
Var UpgradeBackupDirectory
!macro BeamKeepCheckOwnedUserHost Key SkipLabel
  ClearErrors
  EnumRegValue $R0 HKCU "${Key}" 0
  IfErrors ${SkipLabel}
  ReadRegStr $ExistingManifest HKCU "${Key}" ""
  StrCmp $OldInstallDirectory "" host_registration_conflict
  StrCmp $ExistingManifest "$OldInstallDirectory\${HOST_NAME}.json" ${SkipLabel}
  Goto host_registration_conflict
${SkipLabel}:
!macroend

!macro BeamKeepCheckForeignHost Root Key SkipLabel
  ClearErrors
  EnumRegValue $R0 ${Root} "${Key}" 0
  IfErrors ${SkipLabel}
  Goto host_registration_conflict
${SkipLabel}:
!macroend

; Sealed journal history outlives uninstall. A host that cannot read it would treat every
; sealed operation as new and could deliver it again, so setup stops before changing anything.
; A missing manifest is left to the host, which already reports those segments as unknown.
!macro BeamKeepCheckJournalReadable
  IfFileExists "${BEAMKEEP_DATA_DIRECTORY}\operations-v1\segments\MANIFEST.json" 0 journal_readable
  ClearErrors
  FileOpen $R1 "${BEAMKEEP_DATA_DIRECTORY}\operations-v1\segments\MANIFEST.json" r
  IfErrors journal_unreadable
  StrCpy $R2 ""
  FileRead $R1 $R2 20
  FileClose $R1
  StrCmpS $R2 '${JOURNAL_MANIFEST_PREFIX}' journal_readable
journal_unreadable:
  IfSilent journal_unreadable_silent journal_unreadable_show
journal_unreadable_show:
  MessageBox MB_ICONSTOP|MB_OK "This account has BeamKeep capture history that this version cannot read. It was written by a newer BeamKeep, or it is damaged. Setup stopped without changing anything. Install the newer version. Do not delete the history: it stops captures from being saved twice."
journal_unreadable_silent:
  SetErrorLevel 14
  Abort
journal_readable:
!macroend

!macro BeamKeepCheckInstallPath
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File /oname=check-install-path.ps1 "${SOURCE_ROOT}\scripts\check-install-path.ps1"
  File /oname=BeamKeep-install-directory-list.txt "${INSTALL_DIRECTORY_LIST}"
  File /oname=BeamKeep-install-file-list.json "${UNINSTALL_FILE_LIST}"
  File /oname=check-upgrade-ready.ps1 "${SOURCE_ROOT}\scripts\check-uninstall-ready.ps1"
  File /oname=manage-upgrade-backup.ps1 "${SOURCE_ROOT}\scripts\manage-upgrade-backup.ps1"
  nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\check-install-path.ps1" -InstallDirectory "$INSTDIR" -DirectoryListPath "$PLUGINSDIR\BeamKeep-install-directory-list.txt"'
  Pop $0
  Pop $1
  StrCmp $0 "0" install_path_safe
  IfSilent install_path_error_silent install_path_error_show
install_path_error_show:
  MessageBox MB_ICONSTOP|MB_OK "The install folder or one of its package folders is a link, redirected folder, or could not be checked. Setup left it unchanged; choose a regular local folder."
install_path_error_silent:
  SetErrorLevel 10
  Abort
install_path_safe:
!macroend

!macro BeamKeepCheckUpgradeReady
  StrCmp $OldInstallDirectory "" upgrade_ready
  nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\check-upgrade-ready.ps1" -InstallDirectory "$INSTDIR" -FileListPath "$PLUGINSDIR\BeamKeep-install-file-list.json"'
  Pop $0
  Pop $1
  StrCmp $0 "0" upgrade_ready
  IfSilent upgrade_not_ready_silent upgrade_not_ready_show
upgrade_not_ready_show:
  MessageBox MB_ICONSTOP|MB_OK "BeamKeep cannot be upgraded while it or its browser host is running, or while an installed file is in use. Close BeamKeep and the browser, then retry. The existing installation was left unchanged."
upgrade_not_ready_silent:
  SetErrorLevel 10
  Abort
upgrade_ready:
!macroend

Function .onInit
  SetShellVarContext current
  SetRegView 64
  !insertmacro BeamKeepCheckJournalReadable
  ReadRegStr $OldInstallDirectory HKCU "Software\BeamKeep" "InstallDirectory"
  StrCmp $OldInstallDirectory "" oninit_install_dir_known
  StrCpy $INSTDIR $OldInstallDirectory
oninit_install_dir_known:
  StrCpy $InstallRootExisted "0"
  IfFileExists "$INSTDIR" oninit_install_root_exists oninit_install_root_checked
oninit_install_root_exists:
  StrCpy $InstallRootExisted "1"
oninit_install_root_checked:

  ; Do not shadow any existing browser registration. Only direct HKCU entries
  ; pointing at our recorded install directory can be upgraded in place.
  SetRegView 32
  !insertmacro BeamKeepCheckOwnedUserHost "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" edge_user32_done
  !insertmacro BeamKeepCheckForeignHost HKCU "Software\Chromium\NativeMessagingHosts\${HOST_NAME}" edge_chromium_user32_done
  !insertmacro BeamKeepCheckOwnedUserHost "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" chrome_user32_done
  !insertmacro BeamKeepCheckForeignHost HKLM "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" edge_machine32_done
  !insertmacro BeamKeepCheckForeignHost HKLM "Software\Chromium\NativeMessagingHosts\${HOST_NAME}" edge_chromium_machine32_done
  !insertmacro BeamKeepCheckForeignHost HKLM "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" chrome_machine32_done

  SetRegView 64
  !insertmacro BeamKeepCheckOwnedUserHost "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" edge_user64_done
  !insertmacro BeamKeepCheckForeignHost HKCU "Software\Chromium\NativeMessagingHosts\${HOST_NAME}" edge_chromium_user64_done
  !insertmacro BeamKeepCheckOwnedUserHost "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" chrome_user64_done
  !insertmacro BeamKeepCheckForeignHost HKLM "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" edge_machine64_done
  !insertmacro BeamKeepCheckForeignHost HKLM "Software\Chromium\NativeMessagingHosts\${HOST_NAME}" edge_chromium_machine64_done
  !insertmacro BeamKeepCheckForeignHost HKLM "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" chrome_machine64_done

  ReadRegStr $ExistingManifest HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "InstallLocation"
  ClearErrors
  EnumRegValue $R0 HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" 0
  IfErrors arp_registry_empty
  StrCmp $ExistingManifest "" arp_registry_conflict
  StrCmp $ExistingManifest $OldInstallDirectory arp_registry_done
  Goto arp_registry_conflict
arp_registry_conflict:
  IfSilent arp_registry_silent arp_registry_show
arp_registry_show:
  MessageBox MB_ICONSTOP|MB_OK "An uninstall entry already occupies BeamKeep's product name. Setup left it unchanged."
arp_registry_silent:
  SetErrorLevel 10
  Abort
arp_registry_empty:
arp_registry_done:

  !insertmacro BeamKeepCheckInstallPath
  !insertmacro BeamKeepCheckUpgradeReady

  StrCmp $OldInstallDirectory "" 0 shortcuts_preflight_done
  IfFileExists "$SMPROGRAMS\BeamKeep" shortcuts_preflight_conflict
  IfFileExists "$SMPROGRAMS\BeamKeep\BeamKeep.lnk" shortcuts_preflight_conflict
  IfFileExists "$SMPROGRAMS\BeamKeep\Uninstall BeamKeep.lnk" shortcuts_preflight_conflict
  !insertmacro BeamKeepCheckInitialFileCollisions
  !insertmacro BeamKeepCheckInitialDirectoryCollisions
  Goto shortcuts_preflight_done
shortcuts_preflight_conflict:
  IfSilent shortcuts_preflight_silent shortcuts_preflight_show
shortcuts_preflight_show:
  MessageBox MB_ICONSTOP|MB_OK "A BeamKeep Start-menu shortcut already exists. Setup left it unchanged."
shortcuts_preflight_silent:
  SetErrorLevel 10
  Abort

shortcuts_preflight_done:
  SetRegView 64
  Goto oninit_complete
host_registration_conflict:
  IfSilent host_registration_conflict_silent host_registration_conflict_show
host_registration_conflict_show:
  MessageBox MB_ICONSTOP|MB_OK "A Chrome or Edge native messaging registration already uses BeamKeep's host name. Setup left existing registrations unchanged."
host_registration_conflict_silent:
  SetErrorLevel 10
  Abort
install_file_conflict:
  IfSilent install_file_conflict_silent install_file_conflict_show
install_file_conflict_show:
  MessageBox MB_ICONSTOP|MB_OK "A file that BeamKeep needs already exists in this folder. Setup left it unchanged. Choose an empty install folder or use the existing BeamKeep installation."
install_file_conflict_silent:
  SetErrorLevel 10
  Abort
oninit_complete:
FunctionEnd

Function un.onInit
  InitPluginsDir
  SetOutPath "$PLUGINSDIR"
  File /oname=check-uninstall-ready.ps1 "${SOURCE_ROOT}\scripts\check-uninstall-ready.ps1"
  File /oname=BeamKeep-uninstall-file-list.json "${UNINSTALL_FILE_LIST}"
  nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\check-uninstall-ready.ps1" -InstallDirectory "$INSTDIR" -FileListPath "$PLUGINSDIR\BeamKeep-uninstall-file-list.json"'
  Pop $0
  Pop $1
  StrCmp $0 "0" uninstall_preflight_ready
  StrCmp $0 "11" uninstall_preflight_running
  StrCmp $0 "12" uninstall_preflight_busy
  IfSilent uninstall_preflight_error_silent uninstall_preflight_error_show
uninstall_preflight_running:
  IfSilent uninstall_preflight_running_silent uninstall_preflight_running_show
uninstall_preflight_running_show:
  MessageBox MB_ICONSTOP|MB_OK "Close BeamKeep and wait for any active capture to finish, then start uninstall again. No installed files or settings were removed."
uninstall_preflight_running_silent:
  SetErrorLevel 11
  Abort
uninstall_preflight_busy:
  IfSilent uninstall_preflight_busy_silent uninstall_preflight_busy_show
uninstall_preflight_busy_show:
  MessageBox MB_ICONSTOP|MB_OK "BeamKeep files are in use. Close BeamKeep and the browser, then retry uninstall. No installed files or settings were removed."
uninstall_preflight_busy_silent:
  SetErrorLevel 12
  Abort
uninstall_preflight_error_show:
  MessageBox MB_ICONSTOP|MB_OK "BeamKeep could not verify that uninstall is safe. No files or settings were removed. Close BeamKeep and the browser, then retry."
uninstall_preflight_error_silent:
  SetErrorLevel 13
  Abort
uninstall_preflight_ready:
FunctionEnd
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\BeamKeep.App.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Launch BeamKeep settings"
!define MUI_FINISHPAGE_TEXT "BeamKeep is installed for this Windows account. Open the installed Extension folder in Chrome or Edge using the browser's extension developer mode, then follow README.md. This alpha installer does not install the browser extension through a store."
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_LANGUAGE "English"

Section "BeamKeep"
  StrCpy $UpgradeBackupDirectory "$INSTDIR\.BeamKeepUpgradeBackup"
  StrCmp $OldInstallDirectory "" upgrade_backup_ready
  nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\manage-upgrade-backup.ps1" -Operation Prepare -InstallDirectory "$INSTDIR" -FileListPath "$PLUGINSDIR\BeamKeep-install-file-list.json" -BackupDirectory "$UpgradeBackupDirectory"'
  Pop $0
  Pop $1
  StrCmp $0 "0" upgrade_backup_ready
  IfSilent upgrade_backup_failed_silent upgrade_backup_failed_show
upgrade_backup_failed_show:
  MessageBox MB_ICONSTOP|MB_OK "BeamKeep could not prepare a safe upgrade backup. The installed application was left unchanged. Check that the install folder has enough free space and retry."
upgrade_backup_failed_silent:
  SetErrorLevel 10
  Abort
upgrade_backup_ready:
  SetOutPath "$INSTDIR"
  File /r "${PRODUCT_PACKAGE}\*"
  File "${SOURCE_ROOT}\scripts\write-native-host-manifest.ps1"

  nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$INSTDIR\write-native-host-manifest.ps1" -InstallDirectory "$INSTDIR" -ExtensionId "${EXTENSION_ID}" -ManifestPath "$INSTDIR\${HOST_NAME}.json"'
  Pop $0
  Pop $1
  ${If} $0 != "0"
    StrCmp $OldInstallDirectory "" manifest_failure_first_install manifest_failure_upgrade
manifest_failure_first_install:
    Delete "$INSTDIR\${HOST_NAME}.json"
    Delete "$INSTDIR\write-native-host-manifest.ps1"
    !insertmacro BeamKeepDeleteInstalledFiles
    !insertmacro BeamKeepCheckInitialRollbackFiles
    SetOutPath "$TEMP"
    !insertmacro BeamKeepRemoveInstalledDirectories
    StrCmp $InstallRootExisted "1" manifest_failure
    RMDir "$INSTDIR"
    IfFileExists "$INSTDIR" manifest_rollback_root_remains
    Goto manifest_failure
manifest_rollback_root_remains:
    Goto manifest_rollback_incomplete
initial_rollback_files_remain:
    Goto manifest_rollback_incomplete
manifest_failure_upgrade:
    nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\manage-upgrade-backup.ps1" -Operation Rollback -InstallDirectory "$INSTDIR" -FileListPath "$PLUGINSDIR\BeamKeep-install-file-list.json" -BackupDirectory "$UpgradeBackupDirectory"'
    Pop $0
    Pop $1
    StrCmp $0 "0" manifest_failure manifest_rollback_incomplete
manifest_failure:
    IfSilent manifest_failure_silent manifest_failure_show
manifest_failure_show:
    MessageBox MB_ICONSTOP|MB_OK "BeamKeep could not create a valid browser host manifest. Setup stopped without changing browser registrations. Retry setup; if setup reports a file conflict, inspect the install folder before removing anything."
manifest_failure_silent:
    SetErrorLevel 10
    Abort
manifest_rollback_incomplete:
    IfSilent manifest_rollback_incomplete_silent manifest_rollback_incomplete_show
manifest_rollback_incomplete_show:
    MessageBox MB_ICONSTOP|MB_OK "BeamKeep setup failed and could not remove every newly copied file. No browser registration was created. Inspect the selected install folder before retrying or removing files."
manifest_rollback_incomplete_silent:
    SetErrorLevel 13
    Abort
  ${EndIf}

  WriteRegStr HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" "" "$INSTDIR\${HOST_NAME}.json"
  WriteRegStr HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" "" "$INSTDIR\${HOST_NAME}.json"
  CreateDirectory "$SMPROGRAMS\BeamKeep"
  CreateShortcut "$SMPROGRAMS\BeamKeep\BeamKeep.lnk" "$INSTDIR\BeamKeep.App.exe"
  CreateShortcut "$SMPROGRAMS\BeamKeep\Uninstall BeamKeep.lnk" "$INSTDIR\Uninstall.exe"

  WriteRegStr HKCU "Software\BeamKeep" "InstallDirectory" "$INSTDIR"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "DisplayName" "BeamKeep"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "DisplayVersion" "${PRODUCT_VERSION}"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "Publisher" "BeamKeep contributors"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "NoModify" 1
  WriteRegDWORD HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "NoRepair" 1
  StrCmp $OldInstallDirectory "" upgrade_backup_cleanup_done
  nsExec::ExecToStack '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\manage-upgrade-backup.ps1" -Operation Commit -InstallDirectory "$INSTDIR" -FileListPath "$PLUGINSDIR\BeamKeep-install-file-list.json" -BackupDirectory "$UpgradeBackupDirectory"'
  Pop $0
  Pop $1
  StrCmp $0 "0" upgrade_backup_cleanup_done
  IfSilent upgrade_backup_cleanup_done upgrade_backup_cleanup_warning
upgrade_backup_cleanup_warning:
  MessageBox MB_ICONEXCLAMATION|MB_OK "BeamKeep was upgraded successfully, but the temporary upgrade backup could not be removed. It remains at $UpgradeBackupDirectory; inspect it before deleting it."
upgrade_backup_cleanup_done:
SectionEnd

Section "Uninstall"
  SetOutPath "$TEMP"
  !insertmacro BeamKeepDeleteInstalledFiles
  !insertmacro BeamKeepCheckUninstalledFiles
  Goto uninstall_package_files_removed
uninstall_files_remain:
  IfSilent uninstall_files_remain_silent uninstall_files_remain_show
uninstall_files_remain_show:
  MessageBox MB_ICONSTOP|MB_OK "Some BeamKeep files are still in use or could not be removed. The registration and uninstall entry were kept so you can close the relevant app and retry."
uninstall_files_remain_silent:
  SetErrorLevel 12
  Abort
uninstall_package_files_removed:
  Delete "$INSTDIR\com.beamkeep.host.json"
  Delete "$INSTDIR\write-native-host-manifest.ps1"
  !insertmacro BeamKeepCheckGeneratedFiles
  ; Remove and verify shortcuts before the on-disk uninstaller. A late failure
  ; must leave the registration and a usable retry path in place.
  Delete "$SMPROGRAMS\BeamKeep\BeamKeep.lnk"
  IfFileExists "$SMPROGRAMS\BeamKeep\BeamKeep.lnk" uninstall_files_remain
  Delete "$SMPROGRAMS\BeamKeep\Uninstall BeamKeep.lnk"
  IfFileExists "$SMPROGRAMS\BeamKeep\Uninstall BeamKeep.lnk" uninstall_files_remain
  RMDir "$SMPROGRAMS\BeamKeep"
  IfFileExists "$SMPROGRAMS\BeamKeep" uninstall_files_remain
  Delete "$INSTDIR\Uninstall.exe"
  IfFileExists "$INSTDIR\Uninstall.exe" uninstall_files_remain
  SetRegView 32
  ReadRegStr $ExistingManifest HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" ""
  StrCmp $ExistingManifest "$INSTDIR\${HOST_NAME}.json" 0 +3
  DeleteRegValue HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" ""
  DeleteRegKey /ifempty HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}"
  ReadRegStr $ExistingManifest HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" ""
  StrCmp $ExistingManifest "$INSTDIR\${HOST_NAME}.json" 0 +3
  DeleteRegValue HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" ""
  DeleteRegKey /ifempty HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}"
  SetRegView 64
  ReadRegStr $ExistingManifest HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" ""
  StrCmp $ExistingManifest "$INSTDIR\${HOST_NAME}.json" 0 +3
  DeleteRegValue HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}" ""
  DeleteRegKey /ifempty HKCU "Software\Google\Chrome\NativeMessagingHosts\${HOST_NAME}"

  ReadRegStr $ExistingManifest HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" ""
  StrCmp $ExistingManifest "$INSTDIR\${HOST_NAME}.json" 0 +3
  DeleteRegValue HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}" ""
  DeleteRegKey /ifempty HKCU "Software\Microsoft\Edge\NativeMessagingHosts\${HOST_NAME}"

  ReadRegStr $ExistingManifest HKCU "Software\BeamKeep" "InstallDirectory"
  StrCmp $ExistingManifest $INSTDIR 0 +3
  DeleteRegValue HKCU "Software\BeamKeep" "InstallDirectory"
  DeleteRegKey /ifempty HKCU "Software\BeamKeep"

  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "DisplayName"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "DisplayVersion"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "Publisher"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "InstallLocation"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "UninstallString"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "NoModify"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep" "NoRepair"
  DeleteRegKey /ifempty HKCU "Software\Microsoft\Windows\CurrentVersion\Uninstall\BeamKeep"

  !insertmacro BeamKeepRemoveInstalledDirectories
  Sleep 1000
  RMDir "$INSTDIR"
SectionEnd
