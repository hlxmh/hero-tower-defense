# Hero Tower Defense

A top-down, 3D low-poly action roguelite where 1–4 heroes defend a castle against endless waves of monsters arriving from four directions. Built with Godot 4.7.2 (.NET) and C#: game rules live in a pure C# library (`core/`) that has no Godot dependency, and the Godot project (`game/`) is a thin layer on top of it.

## Prerequisites

- **Godot 4.7.2, .NET edition** (the standard edition can't run C#), installed at `/Applications/Godot_mono.app`
- **.NET SDK 10** (pinned in `global.json`)

On macOS with Homebrew:

```sh
brew install --cask godot-mono dotnet-sdk@10
```

The casks need `sudo`, so run this in a normal Terminal window, not from an IDE or agent shell.

The scripts in `scripts/` run Godot as `godot-mono` from `PATH` (the Homebrew cask installs this wrapper for `/Applications/Godot_mono.app`). To use a different binary, set `GODOT`, e.g. `GODOT=/Applications/Godot_mono.app/Contents/MacOS/Godot scripts/smoke-test.sh editor`.

For VS Code, open the repo root and install the recommended extensions (C# Dev Kit, C#, godot-tools).

## Build

```sh
dotnet build HeroTD.sln
```

Warnings are errors (`Directory.Build.props`). In VS Code, this is the default build task.

## Test

```sh
dotnet test --solution HeroTD.sln
```

CI runs the build and tests on every push to `main` and every pull request, plus `scripts/check-tfm.sh`. That script checks that `game/HeroTD.Game.csproj` repeats the `Directory.Build.props` target framework literally.

## Run

- Open `game/` in the Godot editor, or
- In VS Code, run **Launch Game** (or **Launch Editor**) from Run and Debug. Both build first and attach the C# debugger.

## Smoke test

```sh
scripts/smoke-test.sh editor        # run through the Godot editor binary
scripts/smoke-test.sh macos-export  # run the exported macOS app
```

Run `dotnet build HeroTD.sln` before `editor` mode: headless Godot outside the editor does not compile C#, so it would run a stale (or missing) build. Also available as the VS Code `smoke-test` task (editor mode), which builds first.

## Export

Install the Godot export templates once (~1.2 GB download):

```sh
scripts/install-export-templates.sh
```

On a slow or flaky connection, download [the templates archive](https://github.com/godotengine/godot/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_export_templates.tpz) in a browser (it can resume) and install from the file. The script verifies its SHA-512 checksum either way:

```sh
scripts/install-export-templates.sh ~/Downloads/Godot_v4.7.2-stable_mono_export_templates.tpz
```

Then export macOS and Windows builds into `build/` and smoke-test the macOS app:

```sh
scripts/export.sh
```

### Windows check (manual)

Copy `build/windows/` to a Windows machine and run:

```bat
HeroTD.console.exe --headless -- --smoke-test
```

It should exit with code 0 and print a `SMOKE-TEST:` line reporting .NET 10.x.
