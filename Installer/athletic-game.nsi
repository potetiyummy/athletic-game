; Athletic Game installer (NSIS 3.x, Unicode)
; Build:  python Installer/build.py      (see build.py for the required defines)
;
; Defaults: install for all users = ON, desktop shortcut = OFF,
;           location = <system drive>:\Program Files\Athletic-Game\
; A UAC shield is shown on the Install button only when administrator rights are
; actually needed (all-users install, or a folder the current user cannot write to).

Unicode true

!ifndef ARCH
  !define ARCH 64
!endif
!ifndef VERSION
  !error "VERSION is required"
!endif
!ifndef OUTFILE
  !error "OUTFILE is required"
!endif

!define APPNAME "Athletic Game"
!define UNKEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\AthleticGame"

Name "${APPNAME}"
OutFile "${OUTFILE}"
RequestExecutionLevel user
ManifestDPIAware true
ManifestSupportedOS all
!ifdef FAST
  SetCompressor /SOLID zlib   ; quick test builds
!else
  SetCompressor /SOLID lzma
!endif
BrandingText "${APPNAME} v${VERSION} (${ARCH}-bit)"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1033 "ProductName" "${APPNAME}"
VIAddVersionKey /LANG=1033 "FileDescription" "${APPNAME} installer (${ARCH}-bit)"
VIAddVersionKey /LANG=1033 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1033 "ProductVersion" "${VERSION}"

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"
!include "nsDialogs.nsh"
!include "WinMessages.nsh"

!insertmacro GetParameters
!insertmacro GetOptions
!insertmacro GetParent
!insertmacro GetFileName

Var AllUsers
Var MkDesk
Var Elevated
Var NeedAdmin
Var DirEdited
Var Prog
Var ChkAll
Var ChkDesk
Var TxtDir
Var BtnBrowse
Var UnAll
Var LblLang
Var RadJa
Var RadEn
Var RadKo
Var RadZhCN
Var RadZhTW
Var LblDest
Var LblNote
Var Updating
Var Compare
Var AppVer
Var LocalArg
Var NoSelf
Var LangGiven

!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_TEXT "$(RUNGAME)"
!define MUI_FINISHPAGE_RUN_FUNCTION LaunchGame

Page custom OptPre OptLeave
!define MUI_PAGE_CUSTOMFUNCTION_SHOW InstShow
!insertmacro MUI_PAGE_INSTFILES
!define MUI_PAGE_CUSTOMFUNCTION_SHOW FinishShow
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

; The first language is NSIS's fallback, so Japanese goes first. The real default is chosen in DetectLang
; from the Windows UI language (unsupported -> Japanese).
!insertmacro MUI_LANGUAGE "Japanese"
!insertmacro MUI_LANGUAGE "English"
!insertmacro MUI_LANGUAGE "Korean"
!insertmacro MUI_LANGUAGE "SimpChinese"
!insertmacro MUI_LANGUAGE "TradChinese"

LangString LANGLABEL ${LANG_ENGLISH} "Setup language :"
LangString LANGLABEL ${LANG_JAPANESE} "セットアップ言語 :"
LangString LANGLABEL ${LANG_KOREAN} "설치 언어 :"
LangString LANGLABEL ${LANG_SIMPCHINESE} "安装语言 :"
LangString LANGLABEL ${LANG_TRADCHINESE} "安裝語言 :"

LangString OPT_TITLE ${LANG_ENGLISH} "Installation options"
LangString OPT_TITLE ${LANG_JAPANESE} "インストールのオプション"
LangString OPT_TITLE ${LANG_KOREAN} "설치 옵션"
LangString OPT_TITLE ${LANG_SIMPCHINESE} "安装选项"
LangString OPT_TITLE ${LANG_TRADCHINESE} "安裝選項"

LangString OPT_SUB ${LANG_ENGLISH} "Choose how to install ${APPNAME}."
LangString OPT_SUB ${LANG_JAPANESE} "${APPNAME} のインストール方法を選択してください。"
LangString OPT_SUB ${LANG_KOREAN} "${APPNAME}의 설치 방법을 선택하세요."
LangString OPT_SUB ${LANG_SIMPCHINESE} "请选择 ${APPNAME} 的安装方式。"
LangString OPT_SUB ${LANG_TRADCHINESE} "請選擇 ${APPNAME} 的安裝方式。"

LangString ALLUSERS ${LANG_ENGLISH} "Install for all users"
LangString ALLUSERS ${LANG_JAPANESE} "すべてのユーザーにインストールする"
LangString ALLUSERS ${LANG_KOREAN} "모든 사용자에게 설치"
LangString ALLUSERS ${LANG_SIMPCHINESE} "为所有用户安装"
LangString ALLUSERS ${LANG_TRADCHINESE} "為所有使用者安裝"

LangString DESKTOPSC ${LANG_ENGLISH} "Create a desktop shortcut"
LangString DESKTOPSC ${LANG_JAPANESE} "デスクトップ ショートカットを作成"
LangString DESKTOPSC ${LANG_KOREAN} "바탕 화면 바로 가기 만들기"
LangString DESKTOPSC ${LANG_SIMPCHINESE} "创建桌面快捷方式"
LangString DESKTOPSC ${LANG_TRADCHINESE} "建立桌面捷徑"

LangString DEST ${LANG_ENGLISH} "Install location :"
LangString DEST ${LANG_JAPANESE} "インストール先 :"
LangString DEST ${LANG_KOREAN} "설치 위치 :"
LangString DEST ${LANG_SIMPCHINESE} "安装位置 :"
LangString DEST ${LANG_TRADCHINESE} "安裝位置 :"

LangString BROWSE ${LANG_ENGLISH} "Browse..."
LangString BROWSE ${LANG_JAPANESE} "参照..."
LangString BROWSE ${LANG_KOREAN} "찾아보기..."
LangString BROWSE ${LANG_SIMPCHINESE} "浏览..."
LangString BROWSE ${LANG_TRADCHINESE} "瀏覽..."

LangString INSTALLBTN ${LANG_ENGLISH} "Install"
LangString INSTALLBTN ${LANG_JAPANESE} "インストール"
LangString INSTALLBTN ${LANG_KOREAN} "설치"
LangString INSTALLBTN ${LANG_SIMPCHINESE} "安装"
LangString INSTALLBTN ${LANG_TRADCHINESE} "安裝"

LangString ADMINNOTE ${LANG_ENGLISH} "A shield icon on the Install button means administrator permission is required. Windows will ask you to confirm."
LangString ADMINNOTE ${LANG_JAPANESE} "インストールボタンに盾アイコンが表示されているときは管理者権限が必要です（Windows の確認画面が表示されます）。"
LangString ADMINNOTE ${LANG_KOREAN} "설치 버튼에 방패 아이콘이 표시되면 관리자 권한이 필요합니다(Windows 확인 창이 표시됩니다)."
LangString ADMINNOTE ${LANG_SIMPCHINESE} "安装按钮上显示盾牌图标时表示需要管理员权限（Windows 会弹出确认窗口）。"
LangString ADMINNOTE ${LANG_TRADCHINESE} "安裝按鈕上顯示盾牌圖示時表示需要系統管理員權限（Windows 會顯示確認視窗）。"

LangString RUNGAME ${LANG_ENGLISH} "Run ${APPNAME}"
LangString RUNGAME ${LANG_JAPANESE} "${APPNAME} を起動する"
LangString RUNGAME ${LANG_KOREAN} "${APPNAME} 실행"
LangString RUNGAME ${LANG_SIMPCHINESE} "运行 ${APPNAME}"
LangString RUNGAME ${LANG_TRADCHINESE} "執行 ${APPNAME}"

LangString ERR_64ONLY ${LANG_ENGLISH} "This installer is for 64-bit Windows. Please use the 32-bit installer."
LangString ERR_64ONLY ${LANG_JAPANESE} "このインストーラーは 64bit 版 Windows 用です。32bit 版インストーラーを使用してください。"
LangString ERR_64ONLY ${LANG_KOREAN} "이 설치 프로그램은 64비트 Windows용입니다. 32비트 설치 프로그램을 사용하세요."
LangString ERR_64ONLY ${LANG_SIMPCHINESE} "此安装程序适用于 64 位 Windows，请使用 32 位安装程序。"
LangString ERR_64ONLY ${LANG_TRADCHINESE} "此安裝程式適用於 64 位元 Windows，請使用 32 位元安裝程式。"

LangString ERR_ELEV ${LANG_ENGLISH} "Administrator permission was not granted. The installation was not started."
LangString ERR_ELEV ${LANG_JAPANESE} "管理者権限が許可されなかったため、インストールを開始できませんでした。"
LangString ERR_ELEV ${LANG_KOREAN} "관리자 권한이 허용되지 않아 설치를 시작할 수 없습니다."
LangString ERR_ELEV ${LANG_SIMPCHINESE} "未获得管理员权限，无法开始安装。"
LangString ERR_ELEV ${LANG_TRADCHINESE} "未取得系統管理員權限，無法開始安裝。"

LangString UPD_TITLE ${LANG_JAPANESE} "更新しています"
LangString UPD_TITLE ${LANG_ENGLISH} "Updating"
LangString UPD_TITLE ${LANG_KOREAN} "업데이트 중"
LangString UPD_TITLE ${LANG_SIMPCHINESE} "正在更新"
LangString UPD_TITLE ${LANG_TRADCHINESE} "正在更新"

LangString UPD_SUB ${LANG_JAPANESE} "${APPNAME} を最新版に更新しています。インストール先・ショートカット・対象ユーザーは現在の設定のままです。"
LangString UPD_SUB ${LANG_ENGLISH} "Updating ${APPNAME}. The install location, shortcuts and user scope stay as they are."
LangString UPD_SUB ${LANG_KOREAN} "${APPNAME}을(를) 최신 버전으로 업데이트하는 중입니다. 설치 위치, 바로 가기, 대상 사용자는 현재 설정 그대로입니다."
LangString UPD_SUB ${LANG_SIMPCHINESE} "正在将 ${APPNAME} 更新到最新版。安装位置、快捷方式和适用用户保持当前设置。"
LangString UPD_SUB ${LANG_TRADCHINESE} "正在將 ${APPNAME} 更新到最新版。安裝位置、捷徑和適用使用者維持目前設定。"

LangString UPD_DONE_TITLE ${LANG_JAPANESE} "更新が完了しました"
LangString UPD_DONE_TITLE ${LANG_ENGLISH} "Update complete"
LangString UPD_DONE_TITLE ${LANG_KOREAN} "업데이트가 완료되었습니다"
LangString UPD_DONE_TITLE ${LANG_SIMPCHINESE} "更新完成"
LangString UPD_DONE_TITLE ${LANG_TRADCHINESE} "更新完成"

LangString UPD_DONE_TEXT ${LANG_JAPANESE} "${APPNAME} を v${VERSION} に更新しました。変更のあったファイルだけを置き換えています。"
LangString UPD_DONE_TEXT ${LANG_ENGLISH} "${APPNAME} was updated to v${VERSION}. Only changed files were replaced."
LangString UPD_DONE_TEXT ${LANG_KOREAN} "${APPNAME}을(를) v${VERSION}(으)로 업데이트했습니다. 변경된 파일만 교체했습니다."
LangString UPD_DONE_TEXT ${LANG_SIMPCHINESE} "${APPNAME} 已更新到 v${VERSION}。仅替换了有变化的文件。"
LangString UPD_DONE_TEXT ${LANG_TRADCHINESE} "${APPNAME} 已更新到 v${VERSION}。僅替換了有變更的檔案。"

LangString WAITGAME ${LANG_JAPANESE} "ゲームの終了を待っています..."
LangString WAITGAME ${LANG_ENGLISH} "Waiting for the game to close..."
LangString WAITGAME ${LANG_KOREAN} "게임이 종료되기를 기다리는 중..."
LangString WAITGAME ${LANG_SIMPCHINESE} "正在等待游戏退出..."
LangString WAITGAME ${LANG_TRADCHINESE} "正在等待遊戲結束..."

LangString WAITGAME_MSG ${LANG_JAPANESE} "${APPNAME} が起動中です。ゲームを終了してから「再試行」を押してください。"
LangString WAITGAME_MSG ${LANG_ENGLISH} "${APPNAME} is running. Close the game, then click Retry."
LangString WAITGAME_MSG ${LANG_KOREAN} "${APPNAME}이(가) 실행 중입니다. 게임을 종료한 뒤 $\"다시 시도$\"를 누르세요."
LangString WAITGAME_MSG ${LANG_SIMPCHINESE} "${APPNAME} 正在运行。请先退出游戏，然后点击“重试”。"
LangString WAITGAME_MSG ${LANG_TRADCHINESE} "${APPNAME} 正在執行。請先結束遊戲，然後按「重試」。"

LangString ERR_WRITE ${LANG_JAPANESE} "ファイルを書き込めませんでした: "
LangString ERR_WRITE ${LANG_ENGLISH} "Could not write file: "
LangString ERR_WRITE ${LANG_KOREAN} "파일을 쓸 수 없습니다: "
LangString ERR_WRITE ${LANG_SIMPCHINESE} "无法写入文件："
LangString ERR_WRITE ${LANG_TRADCHINESE} "無法寫入檔案："

LangString ERR_DL ${LANG_JAPANESE} "最新版のダウンロードまたはインストールに失敗しました。インターネット接続を確認して、もう一度実行してください。"
LangString ERR_DL ${LANG_ENGLISH} "Failed to download or install the latest version. Check your internet connection and run the installer again."
LangString ERR_DL ${LANG_KOREAN} "최신 버전을 다운로드하거나 설치하지 못했습니다. 인터넷 연결을 확인한 뒤 다시 실행하세요."
LangString ERR_DL ${LANG_SIMPCHINESE} "下载或安装最新版本失败。请检查网络连接后重新运行安装程序。"
LangString ERR_DL ${LANG_TRADCHINESE} "下載或安裝最新版本失敗。請檢查網路連線後重新執行安裝程式。"

; ---------------------------------------------------------------- helpers
Function SetDefaultDir
  ${If} $AllUsers == 1
!if ${ARCH} == 64
    StrCpy $INSTDIR "$PROGRAMFILES64\Athletic-Game"
!else
    StrCpy $INSTDIR "$PROGRAMFILES\Athletic-Game"
!endif
  ${Else}
    StrCpy $INSTDIR "$LOCALAPPDATA\Programs\Athletic-Game"
  ${EndIf}
FunctionEnd

; Stack in: path.  Stack out: 1 if the current user can create files there (or in its nearest existing parent), else 0.
Function CheckWritable
  Pop $R0
  ${Do}
    ${If} ${FileExists} "$R0\*.*"
      ${ExitDo}
    ${EndIf}
    ${GetParent} $R0 $R1
    ${If} $R1 == ""
    ${OrIf} $R1 == $R0
      Push 0
      Return
    ${EndIf}
    StrCpy $R0 $R1
  ${Loop}
  ClearErrors
  FileOpen $R2 "$R0\.athletic_write_test" w
  ${If} ${Errors}
    Push 0
  ${Else}
    FileClose $R2
    Delete "$R0\.athletic_write_test"
    Push 1
  ${EndIf}
FunctionEnd

; Sets $NeedAdmin: 1 when administrator rights are required (all-users install, or a folder the user cannot write to).
Function ComputeNeedAdmin
  StrCpy $NeedAdmin 0
  System::Call 'shell32::IsUserAnAdmin()i.r0'
  ${If} $0 == 0
    ${If} $AllUsers == 1
      StrCpy $NeedAdmin 1
    ${Else}
      Push $INSTDIR
      Call CheckWritable
      Pop $0
      ${If} $0 == 0
        StrCpy $NeedAdmin 1
      ${EndIf}
    ${EndIf}
  ${EndIf}
FunctionEnd

; Toggles the UAC shield on the Install button.
Function UpdateShield
  Call ComputeNeedAdmin
  GetDlgItem $1 $HWNDPARENT 1
  SendMessage $1 0x160C 0 $NeedAdmin   ; BCM_SETSHIELD
FunctionEnd

Function InstShow
  ${If} $Updating == 1
    !insertmacro MUI_HEADER_TEXT "$(UPD_TITLE)" "$(UPD_SUB)"
  ${EndIf}
FunctionEnd

Function FinishShow
  ${If} $Updating == 1
    ${NSD_SetText} $mui.FinishPage.Title "$(UPD_DONE_TITLE)"
    ${NSD_SetText} $mui.FinishPage.Text "$(UPD_DONE_TEXT)"
  ${EndIf}
FunctionEnd

Function LaunchGame
  ; start through Explorer so the game runs un-elevated
  Exec '"$WINDIR\explorer.exe" "$INSTDIR\AthleticGame.exe"'
FunctionEnd

; ---------------------------------------------------------------- language
; Sets $LANGUAGE from the Windows UI language. Unsupported languages fall back to Japanese.
!macro DetectLangFunc UN
Function ${UN}DetectLang
  System::Call 'kernel32::GetUserDefaultUILanguage() i .r0'
  IntOp $1 $0 & 0x3FF          ; primary language id
  StrCpy $LANGUAGE ${LANG_JAPANESE}
  ${If} $1 = 9
    StrCpy $LANGUAGE ${LANG_ENGLISH}
  ${ElseIf} $1 = 17
    StrCpy $LANGUAGE ${LANG_JAPANESE}
  ${ElseIf} $1 = 18
    StrCpy $LANGUAGE ${LANG_KOREAN}
  ${ElseIf} $1 = 4
    ; Chinese: Taiwan / Hong Kong / Macao -> Traditional, everything else -> Simplified
    ${If} $0 = 1028
    ${OrIf} $0 = 3076
    ${OrIf} $0 = 5124
      StrCpy $LANGUAGE ${LANG_TRADCHINESE}
    ${Else}
      StrCpy $LANGUAGE ${LANG_SIMPCHINESE}
    ${EndIf}
  ${EndIf}
FunctionEnd
!macroend
!insertmacro DetectLangFunc ""
!insertmacro DetectLangFunc "un."

; Re-applies all translated texts on the options page after the language radio buttons are changed.
Function RefreshTexts
  !insertmacro MUI_HEADER_TEXT "$(OPT_TITLE)" "$(OPT_SUB)"
  ${NSD_SetText} $LblLang "$(LANGLABEL)"
  ${NSD_SetText} $ChkAll "$(ALLUSERS)"
  ${NSD_SetText} $ChkDesk "$(DESKTOPSC)"
  ${NSD_SetText} $LblDest "$(DEST)"
  ${NSD_SetText} $BtnBrowse "$(BROWSE)"
  ${NSD_SetText} $LblNote "$(ADMINNOTE)"
  GetDlgItem $1 $HWNDPARENT 1
  SendMessage $1 ${WM_SETTEXT} 0 "STR:$(INSTALLBTN)"
  GetDlgItem $1 $HWNDPARENT 2
  SendMessage $1 ${WM_SETTEXT} 0 "STR:$(^CancelBtn)"
FunctionEnd

Function OnLangJa
  Pop $0
  StrCpy $LANGUAGE ${LANG_JAPANESE}
  Call RefreshTexts
FunctionEnd
Function OnLangEn
  Pop $0
  StrCpy $LANGUAGE ${LANG_ENGLISH}
  Call RefreshTexts
FunctionEnd
Function OnLangKo
  Pop $0
  StrCpy $LANGUAGE ${LANG_KOREAN}
  Call RefreshTexts
FunctionEnd
Function OnLangZhCN
  Pop $0
  StrCpy $LANGUAGE ${LANG_SIMPCHINESE}
  Call RefreshTexts
FunctionEnd
Function OnLangZhTW
  Pop $0
  StrCpy $LANGUAGE ${LANG_TRADCHINESE}
  Call RefreshTexts
FunctionEnd

; ---------------------------------------------------------------- init
Function .onInit
  Call DetectLang
  ${GetParameters} $R0
  ClearErrors
  StrCpy $LangGiven 0
  ${GetOptions} $R0 "/LANG=" $R1
  ${IfNot} ${Errors}
    StrCpy $LANGUAGE $R1
    StrCpy $LangGiven 1
  ${EndIf}
  ClearErrors
!if ${ARCH} == 64
  ${IfNot} ${RunningX64}
    MessageBox MB_ICONSTOP|MB_OK "$(ERR_64ONLY)"
    Abort
  ${EndIf}
  SetRegView 64
!endif
  StrCpy $AllUsers 1
  StrCpy $MkDesk 0
  StrCpy $Elevated 0
  StrCpy $DirEdited 0
  StrCpy $Prog 0
  Call SetDefaultDir

  ${GetParameters} $R0
  ClearErrors
  ${GetOptions} $R0 "/ALLUSERS=" $R1
  ${IfNot} ${Errors}
    StrCpy $AllUsers $R1
    Call SetDefaultDir
  ${EndIf}
  ClearErrors
  ${GetOptions} $R0 "/DESKTOP=" $R1
  ${IfNot} ${Errors}
    StrCpy $MkDesk $R1
  ${EndIf}
  ClearErrors
  ${GetOptions} $R0 "/ELEV=" $R1
  ${IfNot} ${Errors}
    StrCpy $Elevated 1
  ${EndIf}
  ClearErrors
  ${GetOptions} $R0 "/INSTDIR=" $R1
  ${IfNot} ${Errors}
    ; strip surrounding quotes if present
    StrCpy $R2 $R1 1
    ${If} $R2 == '"'
      StrCpy $R1 $R1 "" 1
    ${EndIf}
    StrCpy $R2 $R1 1 -1
    ${If} $R2 == '"'
      StrCpy $R1 $R1 -1
    ${EndIf}
    StrCpy $INSTDIR $R1
    StrCpy $DirEdited 1
  ${EndIf}
  ClearErrors
  StrCpy $LocalArg ""
  StrCpy $NoSelf 0
  ${GetOptions} $R0 "/NOSELF=" $R1
  ${IfNot} ${Errors}
    StrCpy $NoSelf 1
  ${EndIf}
  ClearErrors
  ${GetOptions} $R0 "/APPZIP=" $R1   ; testing only
  ${IfNot} ${Errors}
    StrCpy $LocalArg '-LocalZip "$R1"'
  ${EndIf}
  ClearErrors

  ; ---- already installed?  ->  update mode: install location, desktop shortcut and user scope are locked
  StrCpy $Updating 0
  StrCpy $Compare 0
  ReadRegStr $R0 HKLM "${UNKEY}" "InstallLocation"
  ${If} $R0 != ""
  ${AndIf} ${FileExists} "$R0\AthleticGame.exe"
    StrCpy $Updating 1
    StrCpy $AllUsers 1
  ${Else}
    ReadRegStr $R0 HKCU "${UNKEY}" "InstallLocation"
    ${If} $R0 != ""
    ${AndIf} ${FileExists} "$R0\AthleticGame.exe"
      StrCpy $Updating 1
      StrCpy $AllUsers 0
    ${EndIf}
  ${EndIf}
  ${If} $Updating == 1
    StrCpy $INSTDIR $R0
    StrCpy $DirEdited 1
    ${If} $AllUsers == 1
      SetShellVarContext all
      ReadRegStr $R1 HKLM "${UNKEY}" "InstallerLanguage"
    ${Else}
      SetShellVarContext current
      ReadRegStr $R1 HKCU "${UNKEY}" "InstallerLanguage"
    ${EndIf}
    ; keep the desktop shortcut only if it exists now (it is overwritten in place, never duplicated)
    ${If} ${FileExists} "$DESKTOP\${APPNAME}.lnk"
      StrCpy $MkDesk 1
    ${Else}
      StrCpy $MkDesk 0
    ${EndIf}
    ${If} $LangGiven == 0
    ${AndIf} $R1 != ""
      StrCpy $LANGUAGE $R1
    ${EndIf}
    ; elevate right away if the existing install needs administrator rights
    ${If} $Elevated == 0
      Call ComputeNeedAdmin
      ${If} $NeedAdmin == 1
        StrCpy $0 '/ELEV=1 /LANG=$LANGUAGE'
        System::Call 'shell32::ShellExecute(i 0, t "runas", t "$EXEPATH", t r0, i 0, i 1) i .r1'
        ${If} $1 > 32
          Quit
        ${Else}
          MessageBox MB_ICONEXCLAMATION|MB_OK "$(ERR_ELEV)"
          Abort
        ${EndIf}
      ${EndIf}
    ${EndIf}
  ${EndIf}
FunctionEnd

; ---------------------------------------------------------------- options page
Function OptPre
  ${If} $Elevated == 1
  ${OrIf} $Updating == 1
  ${OrIf} ${Silent}
    Abort
  ${EndIf}
  nsDialogs::Create 1018
  Pop $0
  ${If} $0 == error
    Abort
  ${EndIf}
  !insertmacro MUI_HEADER_TEXT "$(OPT_TITLE)" "$(OPT_SUB)"

  ${NSD_CreateLabel} 0 0u 100% 10u "$(LANGLABEL)"
  Pop $LblLang
  ${NSD_CreateFirstRadioButton} 0 10u 19% 12u "日本語"
  Pop $RadJa
  ${NSD_OnClick} $RadJa OnLangJa
  ${NSD_CreateAdditionalRadioButton} 20% 10u 19% 12u "English"
  Pop $RadEn
  ${NSD_OnClick} $RadEn OnLangEn
  ${NSD_CreateAdditionalRadioButton} 40% 10u 19% 12u "한국어"
  Pop $RadKo
  ${NSD_OnClick} $RadKo OnLangKo
  ${NSD_CreateAdditionalRadioButton} 60% 10u 19% 12u "简体中文"
  Pop $RadZhCN
  ${NSD_OnClick} $RadZhCN OnLangZhCN
  ${NSD_CreateAdditionalRadioButton} 80% 10u 20% 12u "繁體中文"
  Pop $RadZhTW
  ${NSD_OnClick} $RadZhTW OnLangZhTW
  ${If} $LANGUAGE == ${LANG_ENGLISH}
    ${NSD_Check} $RadEn
  ${ElseIf} $LANGUAGE == ${LANG_KOREAN}
    ${NSD_Check} $RadKo
  ${ElseIf} $LANGUAGE == ${LANG_SIMPCHINESE}
    ${NSD_Check} $RadZhCN
  ${ElseIf} $LANGUAGE == ${LANG_TRADCHINESE}
    ${NSD_Check} $RadZhTW
  ${Else}
    ${NSD_Check} $RadJa
  ${EndIf}

  ${NSD_CreateCheckbox} 0 30u 100% 12u "$(ALLUSERS)"
  Pop $ChkAll
  ${If} $AllUsers == 1
    ${NSD_Check} $ChkAll
  ${EndIf}
  ${NSD_OnClick} $ChkAll OnAllClick

  ${NSD_CreateCheckbox} 0 44u 100% 12u "$(DESKTOPSC)"
  Pop $ChkDesk
  ${If} $MkDesk == 1
    ${NSD_Check} $ChkDesk
  ${EndIf}

  ${NSD_CreateLabel} 0 62u 100% 10u "$(DEST)"
  Pop $LblDest
  ${NSD_CreateText} 0 74u 82% 12u "$INSTDIR"
  Pop $TxtDir
  ${NSD_OnChange} $TxtDir OnDirChange
  ${NSD_CreateButton} 84% 73u 16% 14u "$(BROWSE)"
  Pop $BtnBrowse
  ${NSD_OnClick} $BtnBrowse OnBrowse

  ${NSD_CreateLabel} 0 94u 100% 24u "$(ADMINNOTE)"
  Pop $LblNote

  GetDlgItem $1 $HWNDPARENT 1
  SendMessage $1 ${WM_SETTEXT} 0 "STR:$(INSTALLBTN)"
  Call UpdateShield
  nsDialogs::Show
FunctionEnd

Function OnAllClick
  Pop $0
  ${NSD_GetState} $ChkAll $AllUsers
  ${If} $DirEdited == 0
    Call SetDefaultDir
    StrCpy $Prog 1
    ${NSD_SetText} $TxtDir $INSTDIR
    StrCpy $Prog 0
  ${EndIf}
  Call UpdateShield
FunctionEnd

Function OnDirChange
  Pop $0
  ${NSD_GetText} $TxtDir $INSTDIR
  ${If} $Prog == 0
    StrCpy $DirEdited 1
  ${EndIf}
  Call UpdateShield
FunctionEnd

Function OnBrowse
  Pop $0
  nsDialogs::SelectFolderDialog "$(DEST)" "$INSTDIR"
  Pop $0
  ${If} $0 != error
    ${GetFileName} $0 $1
    ${If} $1 != "Athletic-Game"
      StrCpy $0 "$0\Athletic-Game"
    ${EndIf}
    ${NSD_SetText} $TxtDir $0
  ${EndIf}
FunctionEnd

Function OptLeave
  ${NSD_GetState} $ChkAll $AllUsers
  ${NSD_GetState} $ChkDesk $MkDesk
  ${NSD_GetText} $TxtDir $INSTDIR
  StrCpy $0 $INSTDIR 1 -1
  ${If} $0 == "\"
    StrCpy $INSTDIR $INSTDIR -1
  ${EndIf}
  ${If} $INSTDIR == ""
    Abort
  ${EndIf}
  Call UpdateShield
  ${If} $NeedAdmin == 1
    ; restart this installer elevated (UAC prompt) with the chosen options, then close this one
    StrCpy $0 '/ELEV=1 /LANG=$LANGUAGE /ALLUSERS=$AllUsers /DESKTOP=$MkDesk /INSTDIR="$INSTDIR"'
    System::Call 'shell32::ShellExecute(i $HWNDPARENT, t "runas", t "$EXEPATH", t r0, i 0, i 1) i .r1'
    ${If} $1 > 32
      HideWindow
      Quit
    ${Else}
      MessageBox MB_ICONEXCLAMATION|MB_OK "$(ERR_ELEV)"
      Abort
    ${EndIf}
  ${EndIf}
FunctionEnd

; ---------------------------------------------------------------- install
!macro WriteUninstallInfo ROOT
  WriteRegStr ${ROOT} "${UNKEY}" "DisplayName" "${APPNAME}"
  WriteRegStr ${ROOT} "${UNKEY}" "DisplayVersion" "$AppVer"
  WriteRegStr ${ROOT} "${UNKEY}" "Publisher" "Athletic Game"
  WriteRegStr ${ROOT} "${UNKEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr ${ROOT} "${UNKEY}" "DisplayIcon" "$INSTDIR\AthleticGame.exe"
  WriteRegStr ${ROOT} "${UNKEY}" "UninstallString" '"$INSTDIR\uninstall.exe"'
  WriteRegStr ${ROOT} "${UNKEY}" "InstallerLanguage" "$LANGUAGE"
  WriteRegDWORD ${ROOT} "${UNKEY}" "NoModify" 1
  WriteRegDWORD ${ROOT} "${UNKEY}" "NoRepair" 1
!macroend

!macro _TrimNL
  ${Do}
    StrCpy $R2 $AppVer 1 -1
    ${If} $R2 == "$\r"
    ${OrIf} $R2 == "$\n"
    ${OrIf} $R2 == " "
      StrCpy $AppVer $AppVer -1
    ${Else}
      ${ExitDo}
    ${EndIf}
  ${Loop}
!macroend
!define TrimNL "!insertmacro _TrimNL"

Section "Install"
  ${If} $AllUsers == 1
    SetShellVarContext all
  ${Else}
    SetShellVarContext current
  ${EndIf}

  InitPluginsDir
  SetOutPath "$INSTDIR"

  ; an existing copy of the game in the target folder => compare files instead of overwriting everything
  ${If} ${FileExists} "$INSTDIR\AthleticGame.exe"
    StrCpy $Compare 1
    ; wait until the running game has exited (its files are locked)
    StrCpy $R8 0
    ${Do}
      ClearErrors
      FileOpen $R0 "$INSTDIR\AthleticGame.exe" a
      ${IfNot} ${Errors}
        FileClose $R0
        ${ExitDo}
      ${EndIf}
      DetailPrint "$(WAITGAME)"
      Sleep 500
      IntOp $R8 $R8 + 1
      ${If} $R8 >= 120
        MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "$(WAITGAME_MSG)" IDRETRY +2
        Abort
        StrCpy $R8 0
      ${EndIf}
    ${Loop}
  ${EndIf}

  ; download the latest app package, verify it and copy only missing/different files (see ag_install.ps1)
  File "/oname=$PLUGINSDIR\ag_install.ps1" "${__FILEDIR__}\ag_install.ps1"
  DetailPrint "$(UPD_SUB)"
  nsExec::ExecToLog '"$SYSDIR\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$PLUGINSDIR\ag_install.ps1" -Arch ${ARCH} -InstDir "$INSTDIR" -Work "$PLUGINSDIR\w" -Compare $Compare -InstallerVersion ${VERSION} -NoSelfUpdate $NoSelf $LocalArg'
  Pop $R0
  ${If} $R0 == 6
    ; this installer is older than the guide file's "installer_min": hand over to the newest installer
    FileOpen $R1 "$PLUGINSDIR\w\selfupdate.txt" r
    FileRead $R1 $R2
    FileClose $R1
    StrCpy $AppVer $R2
    ${TrimNL}
    CopyFiles /SILENT "$AppVer" "$TEMP\AthleticGame-installer-new.exe"
    StrCpy $R3 '/ELEV=1 /NOSELF=1 /ALLUSERS=$AllUsers /DESKTOP=$MkDesk /LANG=$LANGUAGE /INSTDIR="$INSTDIR"'
    ${If} ${Silent}
      StrCpy $R3 "/S $R3"
    ${EndIf}
    Exec '"$TEMP\AthleticGame-installer-new.exe" $R3'
    Quit
  ${EndIf}
  ${If} $R0 != 0
    SetErrorLevel 2
    MessageBox MB_ICONSTOP|MB_OK "$(ERR_DL)" /SD IDOK
    Abort
  ${EndIf}
  FileOpen $R0 "$PLUGINSDIR\w\version.txt" r
  FileRead $R0 $AppVer
  FileClose $R0
  ${TrimNL}
  WriteUninstaller "$INSTDIR\uninstall.exe"

  CreateDirectory "$SMPROGRAMS\${APPNAME}"
  CreateShortcut "$SMPROGRAMS\${APPNAME}\${APPNAME}.lnk" "$INSTDIR\AthleticGame.exe"
  CreateShortcut "$SMPROGRAMS\${APPNAME}\Uninstall ${APPNAME}.lnk" "$INSTDIR\uninstall.exe"
  ${If} $MkDesk == 1
    CreateShortcut "$DESKTOP\${APPNAME}.lnk" "$INSTDIR\AthleticGame.exe"
  ${EndIf}

  ${If} $AllUsers == 1
    !insertmacro WriteUninstallInfo HKLM
  ${Else}
    !insertmacro WriteUninstallInfo HKCU
  ${EndIf}
SectionEnd

; ---------------------------------------------------------------- uninstall
Function un.onInit
!if ${ARCH} == 64
  SetRegView 64
!endif
  Call un.DetectLang
  ReadRegStr $2 HKLM "${UNKEY}" "InstallerLanguage"
  ${If} $2 == ""
    ReadRegStr $2 HKCU "${UNKEY}" "InstallerLanguage"
  ${EndIf}
  ${If} $2 != ""
    StrCpy $LANGUAGE $2
  ${EndIf}
  StrCpy $UnAll 0
  ReadRegStr $0 HKLM "${UNKEY}" "InstallLocation"
  ${If} $0 != ""
    StrCpy $UnAll 1
    System::Call 'shell32::IsUserAnAdmin()i.r1'
    ${If} $1 == 0
      ; installed for all users: start a fresh (elevated) copy of the uninstaller so it can delete itself
      System::Call 'shell32::ShellExecute(i 0, t "runas", t "$INSTDIR\uninstall.exe", t "", i 0, i 1) i .r2'
      Quit
    ${EndIf}
  ${EndIf}
FunctionEnd

Section "Uninstall"
  ${If} $UnAll == 1
    SetShellVarContext all
  ${Else}
    SetShellVarContext current
  ${EndIf}

  Delete "$SMPROGRAMS\${APPNAME}\${APPNAME}.lnk"
  Delete "$SMPROGRAMS\${APPNAME}\Uninstall ${APPNAME}.lnk"
  RMDir "$SMPROGRAMS\${APPNAME}"
  Delete "$DESKTOP\${APPNAME}.lnk"

  ; remove exactly what the installer put there (manifest); anything else (e.g. save data) is left alone
  ClearErrors
  FileOpen $R0 "$INSTDIR\.athletic_manifest.txt" r
  ${IfNot} ${Errors}
    ${Do}
      FileRead $R0 $R1
      ${If} ${Errors}
        ${ExitDo}
      ${EndIf}
      ${Do}
        StrCpy $R2 $R1 1 -1
        ${If} $R2 == "$\r"
        ${OrIf} $R2 == "$\n"
          StrCpy $R1 $R1 -1
        ${Else}
          ${ExitDo}
        ${EndIf}
      ${Loop}
      StrCpy $R3 $R1 2
      StrCpy $R1 $R1 "" 2
      ${If} $R3 == "F "
        Delete "$INSTDIR\$R1"
      ${ElseIf} $R3 == "D "
        RMDir "$INSTDIR\$R1"
      ${EndIf}
    ${Loop}
    FileClose $R0
  ${EndIf}
  Delete "$INSTDIR\.athletic_manifest.txt"
  Delete "$INSTDIR\uninstall.exe"
  RMDir "$INSTDIR"

  ${If} $UnAll == 1
    DeleteRegKey HKLM "${UNKEY}"
  ${Else}
    DeleteRegKey HKCU "${UNKEY}"
  ${EndIf}
SectionEnd
