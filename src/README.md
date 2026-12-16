# Source guide

Build the release from the [project root](../) using [BUILD.md](../BUILD.md). The project explicitly lists all C# source files used in the release.

| Files | Responsibility |
| --- | --- |
| Painel.cs, SeletorIdioma.cs | Application startup, language selection and editing restrictions while the game is running |
| Pastas.cs, Locais.cs | Folder selection, Steam library discovery and local preferences |
| Arquivos.cs | Profile backups, file verification and writing the new save slot |
| Campanha.cs | Campaign data, equipment choices and validation |
| Dialogos.cs, Controles.cs | WPF controls, confirmation dialogs and help |
| Idioma.cs, Textos.cs | English, Spanish and Brazilian Portuguese strings |
| arsenal.ico | Application icon |
