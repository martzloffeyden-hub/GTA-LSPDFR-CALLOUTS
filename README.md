<p align="center"><img src="docs/media/banner.png" alt="LS Callout Packs - Nine large LSPDFR callouts: pursuits, major incidents and Blaine County ops" width="100%"></p>

<p align="center">
  <a href="https://github.com/martzloffeyden-hub/GTA-LSPDFR-CALLOUTS/releases/latest"><img alt="download" src="https://img.shields.io/badge/download-v1.0.0-FFC24D?style=for-the-badge&labelColor=0B1220"></a>
  <a href="#status"><img alt="status" src="https://img.shields.io/badge/status-experimental-FF7A45?style=for-the-badge&labelColor=0B1220"></a>
  <img alt="tests" src="https://img.shields.io/badge/tests-43%20checks-7CFFB2?style=for-the-badge&labelColor=0B1220">
  <img alt="warnings" src="https://img.shields.io/badge/warnings-0-7CFFB2?style=for-the-badge&labelColor=0B1220">
  <img alt="GTA V" src="https://img.shields.io/badge/GTA%20V-Legacy-E8F1FF?style=for-the-badge&labelColor=0B1220">
  <a href="#compatibility"><img alt="Enhanced" src="https://img.shields.io/badge/Enhanced-not%20yet-5A6478?style=for-the-badge&labelColor=0B1220"></a>
  <a href="LICENSE"><img alt="license" src="https://img.shields.io/badge/license-MIT-E8F1FF?style=for-the-badge&labelColor=0B1220"></a>
</p>

<p align="center">
  <a href="https://github.com/martzloffeyden-hub/GTA-LSPDFR-CALLOUTS/releases/latest"><b>Download</b></a> &nbsp;·&nbsp; <a href="#install">Install</a> &nbsp;·&nbsp; <a href="#controls">Controls</a> &nbsp;·&nbsp; <a href="#configuration">Configuration</a> &nbsp;·&nbsp; <a href="docs/ARCHITECTURE.md">Architecture</a> &nbsp;·&nbsp; <a href="https://github.com/martzloffeyden-hub/LOS-SANTOS-ATELIER">Law & order mods in Los Santos Atelier</a>
</p>

---

**LS Callout Packs** · Three LSPDFR callout plugins: LS Interceptor (stolen supercar, street takeover, armored-truck heist), LS Major Incident (bank hostage siege, burning tanker, freeway pileup) and Blaine County Ops (cartel convoy, prison-break manhunt, smuggler plane). Each is a long scene you manage, with suspects that behave like real ones.

## Highlights

- Pursuits with carjackings, killed headlights, nitrous bursts, drive-by gunmen and an escort that rams
- Hostage siege driven by a tension value: negotiate with Y, hold Y to send SWAT
- Freeway pileup whose cause follows the real weather and hour, with START triage and trapped victims
- Burning tanker with a shell temperature model and a BLEVE explosion if the fire is not controlled
- Blaine County calls only north of the city: cartel convoy, manhunt with search circles, smuggler plane
- Compiled against our own reference-only stub; a catalog check proves each RAGE call is known to bind

## Status

> [!WARNING]
> **Experimental: not played in game yet.** It compiles with zero warnings and passes its 43 automated checks, but nobody has driven it in a real session. No gameplay log: RagePluginHook.log in the game folder predates the packs (built 2026-11-16) and has no entry for them, and RageBridge.log has none. The build passes 43 tests and the RAGE catalog check (354 references, 0 problems); Rage Bridge V's offline bind check of the installed plugins also resolved them. First reports are welcome: [open an issue](https://github.com/martzloffeyden-hub/GTA-LSPDFR-CALLOUTS/issues/new/choose).

## Install

**1. Script-mod basics** (GTA V Legacy, story mode):

|  | Version |  |
|---|---|---|
| ScriptHookV | matching your game build | [link](http://www.dev-c.com/gtav/scripthookv/) |
| LSPDFR | 0.4.9 (third party, not shipped) | [link](https://www.lcpdfr.com/lspdfr/) |
| RAGE Plugin Hook | 1.131 (third party, not shipped); or Rage Bridge V in story mode | [link](https://ragepluginhook.net/) |
| Node.js *(optional)* | optional, only to run the catalog check at build time |  |

**2. [Download LS Callout Packs](https://github.com/martzloffeyden-hub/GTA-LSPDFR-CALLOUTS/releases/latest)** (`GTA-LSPDFR-CALLOUTS-v1.0.0.zip`), right-click the zip → *Properties* → *Unblock*, then copy its `scripts` folder into your GTA V folder. It adds:

```
plugins/LSPDFR/LSInterceptor.dll
plugins/LSPDFR/LSMajorIncident.dll
plugins/LSPDFR/BlaineCountyOps.dll
```

**3. Play.** Load story mode and press <kbd>Y</kbd> to interact: negotiate, evacuate, question witnesses (hold 3-4 s to rescue or send SWAT).

Uninstall: delete those files (or run `scripts\uninstall.ps1 -GameDir "<GTA V>"` from a clone, which moves them aside). Your existing `.ini` is never overwritten by `scripts\install.ps1`.

> [!WARNING]
> Single-player only. Never load script mods in GTA Online.

## Controls

| Keys | Action |
|---|---|
| <kbd>Y</kbd> | Interact: negotiate, evacuate, question witnesses (hold 3-4 s to rescue or send SWAT) |
| <kbd>End</kbd> | End the current callout (LSPDFR key) |

## How it works

Each pack registers its callouts when the player goes on duty and reads a per-pack INI that it creates with defaults. Callouts derive from RealCallout (crash-proof Process, 25 minute timeout, single clean-up, radio report). The packs compile against LSPD First Response.dll from the user's game and against ref/RagePluginHook.cs, a stub limited to the members listed in ref/rage_catalog.txt; tools/check_refs.js fails the build if a built DLL references a RAGE member that is not in the catalog.

The full design (main loop, engine facts it relies on, decisions and their reasons) is in **[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)**.

**Player safety.** Scene.Shield makes the player and the player's vehicle fire- and explosion-proof while near one of the callouts' fires or explosions, and clears only the proofs it set. Gunfire is untouched: suspects can shoot back.

## Configuration

Everything lives in `the INI file` (created by the zip, commented in English, never overwritten by the installer).

| Key | Default | Meaning |
|---|---|---|
| `[Callouts]` `SupercarVolee` | `true` | LS Interceptor: stolen supercar |
| `[Callouts]` `RodeoUrbain` | `true` | LS Interceptor: street takeover |
| `[Callouts]` `FourgonBlinde` | `true` | LS Interceptor: armored-truck heist |
| `[Callouts]` `Carambolage` | `true` | LS Major Incident: freeway pileup |
| `[Callouts]` `PriseOtages` | `true` | LS Major Incident: hostage siege |
| `[Callouts]` `CiterneEnFeu` | `true` | LS Major Incident: burning tanker |
| `[Carambolage]` `VehiculesMax` | `12` | Maximum number of wrecks in the pileup |
| `[Callouts]` `ConvoiCartel` | `true` | Blaine County Ops: cartel convoy |
| `[Callouts]` `EvasionPrison` | `true` | Blaine County Ops: prison-break manhunt |
| `[Callouts]` `LargageAerien` | `true` | Blaine County Ops: smuggler plane drop |

INI key names are kept from the original release so existing configurations keep working.

## Compatibility

|  |  |
|---|---|
| GTA V Legacy | supported (built and checked against game build 1.0.3889) |
| ScriptHookVDotNet | 3.x |
| GTA V Enhanced | not yet: n/a (RPH plugins, not SHVDN) (compile probe against ScriptHookVDotNet Enhanced 3.9.0) |

Every PC owner of GTA V Enhanced also owns GTA V Legacy (Steam, Epic and Rockstar Launcher list both), which is where the script-mod ecosystem lives.

## Build from source

```powershell
.\scripts\build.ps1 -GameDir "C:\Path\To\Grand Theft Auto V"
.\scripts\install.ps1 -GameDir "C:\Path\To\Grand Theft Auto V"
```

The build uses the .NET Framework 4 compiler that ships with Windows, treats every warning as an error, runs the test benches, checks the script entry points by reflection and writes `build\BUILD_REPORT.txt` with SHA-256 hashes. The game folder is only read, for compile-time references. Add `-ShvdnEnhancedDir <folder>` to probe the API against ScriptHookVDotNet Enhanced.

**Test bench:** 43 automated checks in `tests/CalloutTests.cs` - Pure rules of the three packs: compass, bail-out and carjacking, nitrous, lights, GPS error, takeover and heist behaviour, pileup size, triage, tanker heating, siege tension, county jurisdiction, search circles.

## Limitations

- Never run in an RPH game session on record
- Only RAGE members already used by installed plugins can be called (catalog-based)
- Blaine County callouts only trigger north of y = 1000
- The member catalog was generated with a local analysis tool that is not published

## Roadmap

- Play-test each callout and tune timings
- English-only callout wording polish and more callouts

## Credits

Concept, game design, rules and in-game testing by **[martzloffeyden-hub](https://github.com/martzloffeyden-hub)**. Code, test benches and documentation written with **[Claude](https://www.anthropic.com/claude)** (Anthropic) in Claude Code, as an AI pair-programmer. Decisions that shaped this mod:

- The project owner's rule 'nothing a mod adds can kill me' became Scene.Shield (fire and explosion proofs near the callouts' hazards)
- The project owner asked for callouts that need management and judgment (negotiation, evacuation, triage) rather than simple shootouts
- The project owner required that nothing unverified is called from RAGE Plugin Hook, which led to the stub plus catalog check

Part of **[Los Santos Atelier](https://github.com/martzloffeyden-hub/LOS-SANTOS-ATELIER)**, an ecosystem of GTA V mods built by one player and Claude.

## Legal

LS Callout Packs is an independent, non-commercial fan project. It is not affiliated with or endorsed by Rockstar Games or Take-Two Interactive. *Grand Theft Auto* and *GTA V* are trademarks of Take-Two Interactive. This repository contains no game files; the mod uses the game you own at runtime. Code is released under the [MIT License](LICENSE).
