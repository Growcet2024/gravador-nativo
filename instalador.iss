; Receita do instalador
[Setup]
AppName=Gravador Leve
AppVersion=1.0
DefaultDirName={autopf}\Gravador Leve
DefaultGroupName=Gravador Leve
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=saida
OutputBaseFilename=GravadorLeve-Instalador
[Files]
Source: "bin\Release\net48\*"; DestDir: "{app}"; Flags: recursesubdirs
[Icons]
Name: "{autoprograms}\Gravador Leve"; Filename: "{app}\GravadorLeve.exe"
Name: "{autodesktop}\Gravador Leve"; Filename: "{app}\GravadorLeve.exe"
