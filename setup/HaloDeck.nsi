Unicode true
RequestExecutionLevel user
ManifestDPIAware true
!include "MUI2.nsh"
!include "x64.nsh"
!include "WinVer.nsh"
!include "FileFunc.nsh"
!include "Sections.nsh"
!define MUI_LANGDLL_ALLLANGUAGES
!define MUI_LANGDLL_WINDOWTITLE "FarinaBook"
!define MUI_LANGDLL_INFO "Choose your language / Scegli la lingua"
Name "FarinaBook"
OutFile "${DEST}"
InstallDir "$LOCALAPPDATA\Programs\FarinaBook"
SetCompressor /SOLID lzma
SetCompressorDictSize 16
!insertmacro MUI_RESERVEFILE_LANGDLL
VIProductVersion "0.13.0.2"
VIAddVersionKey "ProductName" "FarinaBook"
VIAddVersionKey "FileDescription" "FarinaBook Setup (Windows x64)"
VIAddVersionKey "FileVersion" "0.13.0"
VIAddVersionKey "LegalCopyright" "FarinaBook contributors"
!define MUI_ICON "..\src\HaloDeck.ico"
!define MUI_UNICON "..\src\HaloDeck.ico"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\FarinaBook"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TEXT "$(Welcome)"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_COMPONENTS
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
LangString Welcome ${LANG_ENGLISH} "Install FarinaBook for your account. Open Win+A for trackpad gestures, audio, display, power and Farina Hub.$\r$\n$\r$\nPhysical Touch Bar support needs a prepared USB/IP device and internet for the first build. Setup leaves drivers unchanged. Choose whether to start at sign-in on the next page."
LangString Welcome ${LANG_ITALIAN} "Installa FarinaBook per il tuo account. Premi Win+A per gestire trackpad, audio, schermo, energia e Farina Hub.$\r$\n$\r$\nLa Touch Bar fisica richiede USB/IP già configurato e Internet per la prima compilazione. I driver restano invariati. Nella pagina successiva scegli se avviare la suite con Windows."
LangString Ready ${LANG_ENGLISH} "Press Win+A and select Touch Bar. Choose a Windows display for Farina Hub Desktop or set up a prepared T2 Touch Bar. For browser calls, open Meeting and load the extension. Physical Fn requires administrator access. Use the gear to quit."
LangString Ready ${LANG_ITALIAN} "Premi Win+A e apri Touch Bar. Scegli uno schermo per Farina Hub Desktop o configura una Touch Bar T2 predisposta. Per le chiamate web apri Riunione e carica l’estensione. Fn fisico richiede privilegi amministrativi. Per uscire usa l’ingranaggio."
LangString Start ${LANG_ENGLISH} "Open FarinaBook"
LangString Start ${LANG_ITALIAN} "Apri FarinaBook"
LangString KeepFn ${LANG_ENGLISH} "The optional Fn helper is shared with Farina Hub. Remove it as well? Choose No to keep it."
LangString KeepFn ${LANG_ITALIAN} "Il componente Fn è condiviso con Farina Hub. Vuoi rimuoverlo? Scegli No per mantenerlo."
LangString Auto ${LANG_ENGLISH} "Start FarinaBook at sign-in"
LangString Auto ${LANG_ITALIAN} "Avvia FarinaBook con Windows"
LangString CloseFirst ${LANG_ENGLISH} "Quit FarinaBook from Win+A and close Farina Hub first."
LangString CloseFirst ${LANG_ITALIAN} "Esci da FarinaBook tramite Win+A e chiudi Farina Hub prima di procedere."
LangString Required ${LANG_ENGLISH} "Windows 11 x64 required."
LangString Required ${LANG_ITALIAN} "È necessario Windows 11 a 64 bit."
LangString FnOn ${LANG_ENGLISH} "Enable"
LangString FnOn ${LANG_ITALIAN} "Attiva"
LangString FnOff ${LANG_ENGLISH} "Remove"
LangString FnOff ${LANG_ITALIAN} "Rimuovi"
LangString HostWarning ${LANG_ENGLISH} "The browser connection could not be registered. After setup, retry from Win+A → Meeting → Open folder."
LangString HostWarning ${LANG_ITALIAN} "Registrazione del collegamento al browser non riuscita. Dopo l’installazione riprova da Win+A → Riunione → Apri cartella."
Function Launch
  Exec '"$INSTDIR\FarinaBook.exe"'
FunctionEnd
!macro CheckRunning
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\HaloDeckPanel") p.r0'
  System::Call 'kernel32::OpenMutexW(i 0x100000, i 0, w "Local\HaloDeckHardwareSetup") p.r1'
  System::Call 'kernel32::OpenEventW(i 0x100000, i 0, w "Local\FarinaBookPanel05") p.r2'
  ${If} $0 != 0
  ${OrIf} $2 != 0
  ${OrIf} $1 != 0
    SetErrorLevel 2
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
  ; On upgrade, respect an existing installation with sign-in disabled.
  ReadRegStr $4 HKCU "${KEY}" "InstallLocation"
  ${If} $4 == $INSTDIR
  ${AndIfNot} ${FileExists} "$SMSTARTUP\FarinaBook Suite.lnk"
    !insertmacro UnselectSection 1
  ${EndIf}
  ReadRegStr $3 HKLM "SOFTWARE\Microsoft\Windows NT\CurrentVersion" "CurrentBuildNumber"
  ${IfNot} ${RunningX64}
  ${OrIf} $3 < 22000
  ${OrIfNot} ${AtLeastWin10}
    MessageBox MB_OK "$(Required)" /SD IDOK
    Abort
  ${EndIf}
  IfFileExists "$INSTDIR\isolated-test.flag" initdone
  !insertmacro CheckRunning
  initdone:
FunctionEnd
Function un.onInit
  !insertmacro RecallLanguage
  IfFileExists "$INSTDIR\isolated-test.flag" initdone
  !insertmacro CheckRunning
  initdone:
FunctionEnd
Section "FarinaBook + Farina Hub" Main
  SectionIn RO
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
  ClearErrors
  ExecWait '"$INSTDIR\FarinaBook.exe" --register-meetings' $1
  ${If} ${Errors}
  ${OrIf} $1 != 0
    MessageBox MB_OK|MB_ICONEXCLAMATION "$(HostWarning)" /SD IDOK
    ClearErrors
  ${EndIf}
  CreateDirectory "$SMPROGRAMS\FarinaBook"
  Delete "$SMPROGRAMS\FarinaBook\HaloDeck Desktop.lnk"
  CreateShortcut "$SMPROGRAMS\FarinaBook\Farina Hub Desktop.lnk" "$INSTDIR\FarinaBook.exe" "--desktop"
  CreateShortcut "$SMPROGRAMS\FarinaBook\FarinaBook.lnk" "$INSTDIR\FarinaBook.exe"
  Delete "$SMSTARTUP\FarinaBook Suite.lnk"
  Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Enable.lnk"
  Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Enable.lnk"
  Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Remove.lnk"
  Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Remove.lnk"
  Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Attiva.lnk"
  Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Attiva.lnk"
  Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Rimuovi.lnk"
  Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Rimuovi.lnk"
  CreateShortcut "$SMPROGRAMS\FarinaBook\Farina Hub Fn - $(FnOn).lnk" "$INSTDIR\FnSetup.exe" "--enable"
  CreateShortcut "$SMPROGRAMS\FarinaBook\Farina Hub Fn - $(FnOff).lnk" "$INSTDIR\FnSetup.exe" "--remove"
  WriteRegStr HKCU "${KEY}" "DisplayName" "FarinaBook"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.13.0"
  WriteRegStr HKCU "${KEY}" "Publisher" "FarinaBook contributors"
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\FarinaBook.exe"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
  done:
SectionEnd
Section "$(Auto)" Startup
  IfFileExists "$INSTDIR\isolated-test.flag" noStartup
  CreateShortcut "$SMSTARTUP\FarinaBook Suite.lnk" "$INSTDIR\FarinaBook.exe" "--tray"
  noStartup:
SectionEnd
Section "Uninstall"
  SetShellVarContext current
  ReadRegStr $0 HKCU "${KEY}" "InstallLocation"
  ${If} $0 == $INSTDIR
    IfFileExists "$PROGRAMFILES64\HaloDeckFn\HaloDeckFn.exe" 0 skipFn
    IfSilent skipFn
    IfFileExists "$INSTDIR\isolated-test.flag" skipFn
    MessageBox MB_YESNO|MB_DEFBUTTON2 "$(KeepFn)" IDNO skipFn
    ClearErrors
    ExecWait '"$INSTDIR\FnSetup.exe" --remove' $1
    IfErrors 0 +2
      Abort
    ${If} $1 != 0
      Abort
    ${EndIf}
    skipFn:
    ExecWait '"$INSTDIR\FarinaBook.exe" --unregister-meetings'
    Delete "$SMPROGRAMS\FarinaBook\HaloDeck Desktop.lnk"
    Delete "$SMPROGRAMS\FarinaBook\Farina Hub Desktop.lnk"
    Delete "$SMPROGRAMS\FarinaBook\FarinaBook.lnk"
    Delete "$SMSTARTUP\FarinaBook Suite.lnk"
    Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Enable.lnk"
    Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Enable.lnk"
    Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Remove.lnk"
    Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Remove.lnk"
    Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Attiva.lnk"
    Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Attiva.lnk"
    Delete "$SMPROGRAMS\FarinaBook\HaloDeck Fn - Rimuovi.lnk"
    Delete "$SMPROGRAMS\FarinaBook\Farina Hub Fn - Rimuovi.lnk"
    RMDir "$SMPROGRAMS\FarinaBook"
    DeleteRegKey HKCU "${KEY}"
  ${EndIf}
  Delete "$INSTDIR\language.txt"
  !include "${STAGE}\remove.nsh"
  Delete "$INSTDIR\Hardware\HidSharp.dll"
  Delete "$INSTDIR\Hardware\ready.txt.tmp"
  Delete "$INSTDIR\Hardware\ready.txt"
  RMDir "$INSTDIR\Hardware"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
SectionEnd
