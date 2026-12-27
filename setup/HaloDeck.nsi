Unicode true
RequestExecutionLevel user
ManifestDPIAware true
!include "MUI2.nsh"
!include "x64.nsh"
!include "WinVer.nsh"
!include "FileFunc.nsh"
!define MUI_LANGDLL_ALLLANGUAGES
!define MUI_LANGDLL_WINDOWTITLE "HaloDeck"
!define MUI_LANGDLL_INFO "Choose your language / Scegli la lingua"
Name "HaloDeck"
OutFile "${DEST}"
InstallDir "$LOCALAPPDATA\Programs\HaloDeck"
SetCompressor /SOLID lzma
SetCompressorDictSize 16
!insertmacro MUI_RESERVEFILE_LANGDLL
VIProductVersion "0.1.3.0"
VIAddVersionKey "ProductName" "HaloDeck"
VIAddVersionKey "FileDescription" "HaloDeck Setup (Windows x64)"
VIAddVersionKey "FileVersion" "0.1.3"
VIAddVersionKey "LegalCopyright" "HaloDeck contributors"
!define MUI_ICON "..\src\HaloDeck.ico"
!define MUI_UNICON "..\src\HaloDeck.ico"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\HaloDeck"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TEXT "$(Welcome)"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_FUNCTION Launch
!define MUI_FINISHPAGE_RUN_TEXT "$(Start)"
!define MUI_FINISHPAGE_TEXT "$(Ready)"
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Italian"
LangString Welcome ${LANG_ENGLISH} "Install HaloDeck for your Windows account.$\r$\n$\r$\nDesktop runs on screen, even without a Touch Bar. Use the Start menu for the optional hardware mode. It requires a separately configured Apple Touch Bar and internet access.$\r$\n$\r$\nSetup does not change drivers or add a login task."
LangString Welcome ${LANG_ITALIAN} "Installa HaloDeck per il tuo account Windows.$\r$\n$\r$\nLa barra Desktop funziona sullo schermo anche senza Touch Bar. Dal menu Start puoi attivare la modalità hardware, che richiede una Touch Bar già configurata e Internet.$\r$\n$\r$\nIl programma non modifica i driver e non si avvia da solo all'accesso."
LangString Ready ${LANG_ENGLISH} "Open HaloDeck Desktop now, or choose HaloDeck Touch Bar from Start for a prepared device. Close one mode before starting the other. For physical Fn, choose HaloDeck Fn - Enable from Start (optional, administrator access required)."
LangString Ready ${LANG_ITALIAN} "Apri HaloDeck Desktop ora o scegli HaloDeck Touch Bar dal menu Start per un dispositivo già configurato. Chiudi una modalità prima di aprire l'altra. Per Fn fisico scegli HaloDeck Fn - Attiva dal menu Start (facoltativo, richiede privilegi amministrativi)."
LangString Start ${LANG_ENGLISH} "Open HaloDeck Desktop"
LangString Start ${LANG_ITALIAN} "Apri HaloDeck Desktop"
LangString CloseFirst ${LANG_ENGLISH} "Close HaloDeck first."
LangString CloseFirst ${LANG_ITALIAN} "Chiudi prima HaloDeck."
LangString Required ${LANG_ENGLISH} "Windows 10/11 x64 required."
LangString Required ${LANG_ITALIAN} "È necessario Windows 10 o 11 a 64 bit."
LangString FnOn ${LANG_ENGLISH} "Enable"
LangString FnOn ${LANG_ITALIAN} "Attiva"
LangString FnOff ${LANG_ENGLISH} "Remove"
LangString FnOff ${LANG_ITALIAN} "Rimuovi"
Function Launch
  Exec '"$INSTDIR\HaloDeck.exe" --installed --desktop'
FunctionEnd
!macro CheckRunning
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\HaloDeckPanel") p.r0'
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\HaloDeckHardwareSetup") p.r1'
  ${If} $0 != 0
  ${OrIf} $1 != 0
    MessageBox MB_OK "$(CloseFirst)" /SD IDOK
    Abort
  ${EndIf}
!macroend
!macro RecallLanguage
  ClearErrors
  FileOpen $0 "$INSTDIR\language.txt" r
  ${Unless} ${Errors}
    FileRead $0 $1 2
    FileClose $0
    ${If} $1 == "it"
      StrCpy $LANGUAGE ${LANG_ITALIAN}
    ${ElseIf} $1 == "en"
      StrCpy $LANGUAGE ${LANG_ENGLISH}
    ${EndIf}
  ${EndUnless}
  ClearErrors
!macroend
Function .onInit
  !insertmacro RecallLanguage
  ${If} ${Silent}
    ${GetParameters} $0
    ${GetOptions} $0 "/LANG=" $1
    ${If} $1 == "it"
      StrCpy $LANGUAGE ${LANG_ITALIAN}
    ${ElseIf} $1 == "en"
      StrCpy $LANGUAGE ${LANG_ENGLISH}
    ${EndIf}
    ClearErrors
  ${Else}
    !insertmacro MUI_LANGDLL_DISPLAY
  ${EndIf}
  ${IfNot} ${RunningX64}
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_OK "$(Required)" /SD IDOK
    Abort
  ${EndIf}
  !insertmacro CheckRunning
FunctionEnd
Function un.onInit
  !insertmacro RecallLanguage
  !insertmacro CheckRunning
FunctionEnd
Section
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  File /r "${STAGE}\files\*"
  ClearErrors
  FileOpen $0 "$INSTDIR\language.txt" w
  ${If} $LANGUAGE == ${LANG_ITALIAN}
    FileWrite $0 "it"
  ${Else}
    FileWrite $0 "en"
  ${EndIf}
  FileClose $0
  IfErrors 0 +2
    Abort
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  Delete "$INSTDIR\Hardware\ready.txt"
  IfFileExists "$INSTDIR\isolated-test.flag" done
  CreateDirectory "$SMPROGRAMS\HaloDeck"
  CreateShortcut "$SMPROGRAMS\HaloDeck\HaloDeck Desktop.lnk" "$INSTDIR\HaloDeck.exe" "--installed --desktop"
  CreateShortcut "$SMPROGRAMS\HaloDeck\HaloDeck Touch Bar.lnk" "$INSTDIR\HaloDeck.exe" "--prepare"
  Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Enable.lnk"
  Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Remove.lnk"
  Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Attiva.lnk"
  Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Rimuovi.lnk"
  CreateShortcut "$SMPROGRAMS\HaloDeck\HaloDeck Fn - $(FnOn).lnk" "$INSTDIR\FnSetup.exe" "--enable"
  CreateShortcut "$SMPROGRAMS\HaloDeck\HaloDeck Fn - $(FnOff).lnk" "$INSTDIR\FnSetup.exe" "--remove"
  WriteRegStr HKCU "${KEY}" "DisplayName" "HaloDeck"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.1.3"
  WriteRegStr HKCU "${KEY}" "Publisher" "HaloDeck contributors"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\HaloDeck.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  done:
SectionEnd
Section "Uninstall"
  SetShellVarContext current
  ReadRegStr $0 HKCU "${KEY}" "InstallLocation"
  ${If} $0 == $INSTDIR
    IfFileExists "$PROGRAMFILES64\HaloDeckFn\HaloDeckFn.exe" 0 skipFn
    IfSilent skipFn
    ExecWait '"$INSTDIR\FnSetup.exe" --remove' $1
    ${If} $1 != 0
      Abort
    ${EndIf}
    skipFn:
    Delete "$SMPROGRAMS\HaloDeck\HaloDeck Desktop.lnk"
    Delete "$SMPROGRAMS\HaloDeck\HaloDeck Touch Bar.lnk"
    Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Enable.lnk"
    Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Remove.lnk"
    Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Attiva.lnk"
    Delete "$SMPROGRAMS\HaloDeck\HaloDeck Fn - Rimuovi.lnk"
    RMDir "$SMPROGRAMS\HaloDeck"
    DeleteRegKey HKCU "${KEY}"
  ${EndIf}
  Delete "$INSTDIR\language.txt"
  !include "${STAGE}\remove.nsh"
  Delete "$INSTDIR\Hardware\HidSharp.dll"
  Delete "$INSTDIR\Hardware\ready.txt"
  RMDir "$INSTDIR\Hardware"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
