# Arsenal 2.4 for Tomb Raider (2013)

Arsenal is a standalone Windows editor for single-player campaign saves. It lets players change Lara’s equipment in a new save slot while preserving the original. The interface is available in English, Spanish and Brazilian Portuguese.

[Build instructions and release hashes](BUILD.md) · [Source files](src/) · [Nexus Mods listing](https://www.nexusmods.com/tombraider2013/mods/262?tab=files)

## Review the release

This repository contains the source for version 2.4, Nexus Mods file 630. The release build uses the .NET 10 Windows desktop SDK and targets Windows x64. See [BUILD.md](BUILD.md) for the exact SDK version, build commands, and the SHA-256 checksums of the published archive and executable.

The repository contains no game files, compiled application, saved campaigns or development test data. The source includes conditional code for a separate test harness. The normal release build excludes it.

## How the editor handles saves

1. Exit Tomb Raider and wait for cloud sync to finish.
2. Confirm your game folder and save profile. Check the source slot, date and progress.
3. Choose your equipment and review the destination before confirming. Arsenal backs up the profile and writes the edited campaign to an empty slot.
4. Close Arsenal, start the game and load the new slot from the save list.

The editor stores its settings and backups under `%LOCALAPPDATA%\TR2013 Arsenal`. Keep a save from before any scripted pickup. Acquiring equipment early can interfere with story events.

## Credits

Arsenal was developed by **gustavoh910** on Nexus Mods using OpenAI Codex for code generation, UI design, testing, localization and documentation. Tomb Raider belongs to its respective rights holders. This is an independent project.
