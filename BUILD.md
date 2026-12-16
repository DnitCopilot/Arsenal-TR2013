# Arsenal 2.4 for Tomb Raider (2013)

This source package accompanies Nexus Mods entry [262](https://www.nexusmods.com/tombraider2013/mods/262?tab=files). It includes the WPF project, all C# files referenced by the release build and the application icon. The original download contains the published executable, user guides and runtime notices. The game, private save files and the separate development test harness are unnecessary for a release build.

## Build on Windows x64

The release was built using the .NET SDK 10.0.405 and .NET 10.0.16 runtime packs. From the directory containing Arsenal.csproj, run the following commands in PowerShell.

~~~powershell
dotnet --version
dotnet restore .\Arsenal.csproj
dotnet publish .\Arsenal.csproj -c Release --no-restore -o .\publish
Get-FileHash -Algorithm SHA256 -LiteralPath .\publish\Arsenal-TR2013-2.4.exe
~~~

Use the normal Release configuration. The project specifies a compressed, self-contained, single-file Windows x64 build. The ENSAIO conditional compilation symbol is reserved for development tests and is unset in the release. No installation or execution of Arsenal is needed to verify the build.

## Release hashes (SHA-256)

- Nexus archive, file 630, version 2.4  
  `6c6accea23d531c3e8dba6fb46d6ddd4363166a7b4c32f128bf7dcbde820a1e2`
- Arsenal-TR2013-2.4.exe inside the archive  
  `dab74a513f92f111e6be8e4ea7d73345446f893064f00a08cee1730a5282b338`

## Scope of the program

- Locais.cs and Pastas.cs discover local Steam libraries, validate the selected game and campaign folders and store user preferences.
- Painel.cs, SeletorIdioma.cs and Arquivos.cs check whether Tomb Raider is running to prevent editing during play.
- Campanha.cs reads the local campaign format and prepares inventory changes.
- Arquivos.cs verifies backups in the user's local application data and writes a new save to an empty slot. Dialogos.cs can open the backup directory at the user's request.
- The editor is separate from the game. This release includes no in-game plugin.
