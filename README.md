# Composite Search

Multi-tag search extension for RimWorld 1.6. Enter semicolon-separated terms (for example `river;caves`) in the world map search bar to require every term to match.

## Features
- Adds AND-style multi-tag matching for world-map search results.
- Falls back to vanilla behaviour for simple, single-term queries.
- Ignores blank terms so queries like `river;;caves` still work.

## Building
1. Install the .NET Framework 4.7.2 targeting pack and the RimWorld 1.6 assemblies locally.
2. Adjust the `RimWorldManagedDir` property (and optionally `HarmonyDllPath` if Harmony lives elsewhere) in `Source/CompositeSearch.csproj` if your RimWorld installation lives somewhere other than the default Steam path.
3. From the repository root run:
   ```powershell
   dotnet build Source/CompositeSearch.csproj -c Release
   ```
4. The compiled `CompositeSearch.dll` will be written to `Assemblies/`.

## Installation
1. Copy the entire repository folder into your RimWorld `Mods` directory (or create a symlink).
2. Ensure `Assemblies/CompositeSearch.dll` is present.
3. Activate “Multi-Tag Search” in the RimWorld mod list.

## Development Notes
- Harmony patches target `Verse.SearchUtility.Matches` and `RimWorld.Planet.WorldInspectPaneUtility.MatchesSearch`. Warnings are logged if either signature changes.
- The helper splits the search string on `;`, trims entries, and performs case-insensitive `IndexOf` checks against the label text.

## Usage
- Toggle `Enable verbose logging` in the mod settings if you need detailed diagnostics in the RimWorld log.

- Enter `river;caves` to highlight only world tiles containing both “river” _and_ “caves”.
- Plain searches such as `river` continue to behave exactly like vanilla.
- Stray semicolons are ignored, so `river; ;caves` still matches tiles containing both keywords.
