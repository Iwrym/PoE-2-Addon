# POE2 Planner Desktop

A standalone Windows desktop companion for manually organizing farming plans, trade goals, and session notes. It does not attach to the game, read process memory, automate input, or fetch live prices. All entries are user-provided and stored locally in `%LOCALAPPDATA%\POE2Planner\planner.json`.

## Build and run

From `POE2Radar-Base` with the .NET 10 SDK installed:

```powershell
dotnet run --project src\POE2Planner.Desktop\POE2Planner.Desktop.csproj
```

The app includes editable grids with per-tab filtering; add, remove, and duplicate actions; dark/light themes; a configurable accent color; local JSON persistence; JSON export; and keyboard shortcuts (`Ctrl+S`, `Ctrl+1` through `Ctrl+4`).

A self-contained Windows x64 build is available at `POE2Radar-Base/publish/POE2Planner/POE2Planner.exe`.
