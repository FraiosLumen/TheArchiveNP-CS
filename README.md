# The Archive - NP

A simple console note-keeping app built with C# (.NET 10) and SQLite.
Write, update, search, read, and delete multi-line notes from the terminal.

## Features
- Write multi-line notes (type `SAVE` on a new line to finish)
- Update and delete notes (with confirmation)
- Search notes by title or content
- **Portable database:** everything is stored in a single `notes.db` file next to the program. It is created automatically on first run.

## Run from source
Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run
```

## Build a portable copy (no .NET needed on the target PC)
```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
Copy the contents of `bin\Release\net10.0\win-x64\publish\` to any Windows PC or USB drive and run `ArchiveNP.exe`.

## Backup
Close the app and copy `notes.db`.

## Roadmap
- Different tables (with entries per table) per persona

© 2025-2026, Franvayy Ioaosi
