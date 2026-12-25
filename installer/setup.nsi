Unicode true
!include MUI2.nsh
!define VER "1.10.2"
!define UN "Software\Microsoft\Windows\CurrentVersion\Uninstall\KlikKeyboard"
Name "Klik Keyboard"
OutFile "..\build\KlikKeyboard-Setup-${VER}.exe"
InstallDir "$LOCALAPPDATA\Programs\KlikKeyboard"
RequestExecutionLevel user
!define MUI_ICON ..\assets\app.ico
!define MUI_UNICON ..\assets\app.ico
!define MUI_FINISHPAGE_RUN "$INSTDIR\KlikKeyboard.exe"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Indonesian"
LangString S_APP ${LANG_ENGLISH} "Application"
LangString S_APP ${LANG_INDONESIAN} "Aplikasi"
LangString S_DESK ${LANG_ENGLISH} "Desktop shortcut"
LangString S_DESK ${LANG_INDONESIAN} "Shortcut di Desktop"
LangString S_AUTO ${LANG_ENGLISH} "Start automatically with Windows"
LangString S_AUTO ${LANG_INDONESIAN} "Jalan otomatis saat Windows menyala"
Function .onInit
  StrCpy $LANGUAGE ${LANG_ENGLISH}
  !insertmacro MUI_LANGDLL_DISPLAY
FunctionEnd
VIProductVersion "${VER}.0"
VIAddVersionKey "ProductName" "Klik Keyboard"
VIAddVersionKey "CompanyName" "M.ABD.H Corporation"
VIAddVersionKey "FileDescription" "Klik Keyboard Setup"
VIAddVersionKey "FileVersion" "${VER}"
VIAddVersionKey "LegalCopyright" "Copyright (c) 2026 M.ABD.H Corporation"

!macro CloseApp
  nsExec::Exec 'taskkill /F /IM KlikKeyboard.exe'
  Pop $0
  Sleep 800
!macroend

Section "$(S_APP)"
  SectionIn RO
  ClearErrors
  ReadRegDWORD $0 HKCU "Software\KlikKeyboard" "lang"
  IfErrors 0 langdone
  StrCpy $0 0
  StrCmp $LANGUAGE ${LANG_INDONESIAN} 0 +2
  StrCpy $0 1
  WriteRegDWORD HKCU "Software\KlikKeyboard" "lang" $0
  langdone:
  !insertmacro CloseApp
  SetOutPath $INSTDIR
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "KlikKeyboard"
  File ..\build\KlikKeyboard.exe
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\Klik Keyboard.lnk" "$INSTDIR\KlikKeyboard.exe"
  WriteRegStr HKCU "${UN}" "DisplayName" "Klik Keyboard"
  WriteRegStr HKCU "${UN}" "Publisher" "M.ABD.H Corporation"
  WriteRegStr HKCU "${UN}" "DisplayVersion" "${VER}"
  WriteRegStr HKCU "${UN}" "DisplayIcon" "$INSTDIR\KlikKeyboard.exe"
  WriteRegStr HKCU "${UN}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
SectionEnd
Section "$(S_DESK)"
  CreateShortcut "$DESKTOP\Klik Keyboard.lnk" "$INSTDIR\KlikKeyboard.exe"
SectionEnd
Section "$(S_AUTO)"
  WriteRegStr HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "KlikKeyboard" '"$INSTDIR\KlikKeyboard.exe" /background'
SectionEnd
Section "Uninstall"
  !insertmacro CloseApp
  Delete "$INSTDIR\KlikKeyboard.exe"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\Klik Keyboard.lnk"
  Delete "$DESKTOP\Klik Keyboard.lnk"
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "KlikKeyboard"
  DeleteRegKey HKCU "${UN}"
  DeleteRegKey HKCU "Software\KlikKeyboard"
SectionEnd
