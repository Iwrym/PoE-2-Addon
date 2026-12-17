# Astral — Path of Exile 2 external radar prototype

An offline-first browser radar built on the supplied POE2Radar 0.19.2 project, stored in [`POE2Radar-Base`](./POE2Radar-Base). Its original MIT license and project sources are retained there. Open the radar from the base app at `http://localhost:7777/radar` so its same-origin, loopback-only API can provide live data. The demo and empty providers remain available without the base app.

## Current state

- The demo provider uses hand-authored SVG geometry and animated coordinates; it is not extracted from Path of Exile 2.
- The POE2Radar provider reads the base app's local `/terrain`, `/player`, `/entities`, and `/landmarks` read endpoints. `/terrain` serves the decoded walkable grid from the base app's existing per-area game-client reader.
- Pan, zoom, north/player-up modes, follow toggle, layer visibility, custom markers, offline empty canvas, automatic live area refreshes, and landmarks are supported by the browser interface.
- Geometry sources are adapted by [map-provider.js](./map-provider.js); player feeds are isolated in [player-tracker.js](./player-tracker.js).
- The base app reads Path of Exile 2 process memory. The browser page does not attach to the game process; it reads only the base app's loopback API. No input automation is used by this browser radar.
- Full-map revelation and the completeness/orientation of the exported grid have **not** been demonstrated against a live Path of Exile 2 area. Explored/unexplored percentages are therefore reported as unknown for live data.

## Map-data investigation

The supplied base project documents its `Poe2Live.Terrain()` reader as unpacking the current area's walkable grid and uses that grid in its native overlay. A live session confirmed that the browser receives a 1174 × 1357 grid and a player position in the same area hash; the player's sampled cell was walkable. A visual comparison across multiple layouts is still needed to establish grid origin, orientation, and completeness. The browser does not infer explored/fog state from walkability. [Base terrain reader](./POE2Radar-Base/src/POE2Radar.Core/Game/Poe2Live.cs) · [PoE2 Wiki: Map overlay](https://www.poe2wiki.net/wiki/Map_overlay)

Community tooling demonstrates a possible *technical* source: the open-source POE2Radar describes reading terrain and entity data from the running client and extracting tile landmarks. That is a reverse-engineered memory-reading approach, not a public/supported data provider, and this prototype does not use it. Its results and compatibility need independent validation before any integration. [POE2Radar project](https://github.com/Sikaka/POE2Radar)

ExileData publishes extracted game data, and patch tracking shows minimap assets among game bundle changes. Those are useful offline research leads for static tile art/metadata, but neither source as reviewed demonstrates complete per-instance randomized corridors, room connectivity, unexplored terrain, and player coordinates. Static assets alone must not be presented as a revealed live layout. [ExileData downloads](https://docs.exiledata.dev/downloads) · [PoE 2 patch file changes](https://steamdb.info/patchnotes/27312575/)

## Next engineering step

Compare the live grid against the in-game map over multiple layouts. Record screenshots and check grid proportions, orientation, boundaries, transitions, and how walkable cells relate to unexplored terrain before describing the grid as a complete map reveal. The available API does not provide explored/fog state. Keep simulated providers available for UI development and offline use.

## Run with the supplied base

The base project targets .NET 10 on Windows x64. Build and run it as described in [`POE2Radar-Base/README.md`](./POE2Radar-Base/README.md); once it is running, open `http://localhost:7777/radar`. The base app requires administrator rights to read the game process. This integration adds read-only `/player` and `/terrain` endpoints and embeds the browser page and its modules in the app.

## Native desktop planner

The separate [POE2 Planner Desktop](./POE2Radar-Base/src/POE2Planner.Desktop/README.md) is a native Windows companion for user-entered farming plans, trade goals, and session notes. It does not connect to the game or automate gameplay. Start it from `POE2Radar-Base` with `dotnet run --project src\POE2Planner.Desktop\POE2Planner.Desktop.csproj`.
