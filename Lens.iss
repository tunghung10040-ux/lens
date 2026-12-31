; Bo cai Lens - mo bang Inno Setup 6 roi bam Compile (F9)
#define AppVersion "1.0.0"
; tu tim Tesseract o hai cho cai dat thuong gap
#define TessDir "C:\Program Files\Tesseract-OCR"
#if !FileExists(TessDir + "\tesseract.exe")
  #define TessDir GetEnv("LOCALAPPDATA") + "\Programs\Tesseract-OCR"
#endif
#if !FileExists(TessDir + "\tesseract.exe")
  #error Khong tim thay tesseract.exe. Hay sua dong TessDir trong Lens.iss thanh thu muc cai Tesseract.
#endif

[Setup]
AppId={{6F1C2B7A-9D4E-4C55-A1B8-3E2F7C9D0A41}
AppName=Lens
AppVersion={#AppVersion}
AppPublisher=Bokkie Tools
DefaultDirName={localappdata}\Programs\Lens
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
SetupIconFile=lens.ico
UninstallDisplayIcon={app}\Lens.exe
OutputBaseFilename=LensSetup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
AppMutex=BokkieLens

[Files]
Source: "Lens.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "links.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "tessdata\*.traineddata"; DestDir: "{app}\tessdata"; Flags: ignoreversion
Source: "{#TessDir}\tesseract.exe"; DestDir: "{app}\tesseract"; Flags: ignoreversion
; bo cac DLL chi dung cho cong cu huan luyen, tesseract.exe khong can
Source: "{#TessDir}\*.dll"; Excludes: "libcairo-2.dll,libdatrie-1.dll,libffi-8.dll,libfontconfig-1.dll,libfreetype-6.dll,libfribidi-0.dll,libgio-2.0-0.dll,libglib-2.0-0.dll,libgmodule-2.0-0.dll,libgobject-2.0-0.dll,libgraphite2.dll,libharfbuzz-0.dll,libicudt75.dll,libicuin75.dll,libicuuc75.dll,libpango-1.0-0.dll,libpangocairo-1.0-0.dll,libpangoft2-1.0-0.dll,libpangowin32-1.0-0.dll,libpcre2-8-0.dll,libpixman-1-0.dll,libthai-0.dll"; DestDir: "{app}\tesseract"; Flags: ignoreversion

Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "PRIVACY.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "licenses\*"; DestDir: "{app}\licenses"; Flags: ignoreversion

[Tasks]
Name: "desktopicon"; Description: "Tạo biểu tượng ngoài màn hình"; Flags: unchecked

[Icons]
Name: "{autoprograms}\Lens"; Filename: "{app}\Lens.exe"
Name: "{autodesktop}\Lens"; Filename: "{app}\Lens.exe"; Tasks: desktopicon

[Registry]
; go muc khoi dong cung Windows khi go cai dat
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "BokkieLens"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\Lens.exe"; Description: "Mở Lens"; Flags: nowait postinstall skipifsilent
