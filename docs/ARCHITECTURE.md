# LS Callout Packs - architecture

## The problem

LSPDFR callouts are C# plugins loaded by RAGE Plugin Hook (RPH). This repository holds three callout packs that
add large, scripted scenes: pursuit-centred calls (`LSInterceptor`), large incidents to manage (`LSMajorIncident`) and
sheriff calls in Blaine County (`BlaineCountyOps`). They are not SHVDN mods: there is no `script_types`, and the three
assemblies go to `plugins\LSPDFR\`. They need LSPDFR 0.4.9 and RAGE Plugin Hook 1.131 (both third party, not shipped, and
the packs also run under Rage Bridge V, which provides the same API inside ScriptHookVDotNet).

## Layout

| Folder | Role |
| --- | --- |
| `core/` | Shared by the three packs: `Runtime.cs` (native helpers, INI wrapper with created-on-first-use defaults, logging, radio notifications, spawn helpers), `Scene.cs` (the callout base class `RealCallout`, scene cleanup, the `Shield`), `PursuitBrain.cs` (what real suspects do), `Tracker.cs` (search circle), `CoreRules.cs` (pure rules) |
| `packs/Interceptor/` | Stolen supercar, street takeover, armored-truck heist |
| `packs/MajorIncident/` | Bank hostage siege, tanker truck fire (BLEVE), freeway pileup, with `Crews.cs` for responding fire engines and ambulances |
| `packs/BlaineCounty/` | Cartel convoy, prison-break manhunt, smuggler plane drop |
| `ref/RagePluginHook.cs`, `ref/rage_catalog.txt` | Reference-only compile stub and the catalog of RAGE members it allows |
| `tools/check_refs.js` | Node tool that checks every RAGE member the built DLLs reference against the catalog |
| `tests/CalloutTests.cs` | Test bench for the pure rules (43 checks) |

## Compiling without the third-party assemblies

The packs compile against `LSPD First Response.dll` taken from the user's own game (`plugins\`, reference only, never
copied) and against `ref/RagePluginHook.cs`, our own reference-only stub. The stub declares only the types and members the packs
call, with bodies that throw: its purpose is to make the compiler reject anything that is not in the catalog. It is compiled
to `build/RagePluginHook.dll` for compilation only and is never packaged or shipped (the release contains the three pack
DLLs only). `ref/` holds only member names and signatures, no decompiled code.

The catalog (`ref/rage_catalog.txt`) lists the RAGE members already called by plugins that work in the author's installation,
so the packs can only use API that is known to bind in the real game. After each build,
`scripts/build.post.ps1` runs `tools/check_refs.js`: it reads the metadata of the built DLLs and fails the build if an emitted
member reference is not in the catalog or if a RAGE type's class/value-type kind differs. If Node.js is missing the check is
skipped with a message.

## Main loop

Each pack's `Main` plugin class registers its callouts when the player goes on duty
(`Functions.OnOnDutyStateChanged`), reading `plugins\LSPDFR\<Pack>.ini` which it creates with defaults the first time
(`[Callouts]` toggles and `[Carambolage] VehiculesMax` for the pileup size). Each callout derives from `RealCallout`: a
crash-proof `Process`, the End key to end it (LSPDFR's), a 25 minute timeout, one clean-up path that undoes everything
spawned (`Scene`), and a radio report at the end. The interact key is Y; holds (3 or 4 s) rescue or evacuate people.

- **Interceptor.** `PursuitBrain` adds what real suspects do on top of the LSPDFR pursuit: carjacking after a bail-out,
  lights off at night, nitrous bursts on straights, gunmen who keep shooting from the car, an escort that rams. A GPS
  tracker gives a search circle with periodic position fixes (never the exact position) through `Tracker`.
- **Major incidents.** A hostage siege driven by a tension value (calls with Y, hold Y to send SWAT), a freeway pileup
  whose cause follows the real weather and hour (fog, rain, drunk driver, phone), with START triage and trapped victims, a
  tanker whose shell temperature rises with the fire and falls under the hoses (BLEVE at 100 %).
- **Blaine County.** Only north of y = 1000 (`BlaineRules.InCounty`). A cartel convoy that splits within 220 m, a manhunt
  with search circles that grow and shrink with leads, a plane dropping bales to a ground crew.

## Key design decisions

- **Pure rules in separate files.** Every threshold lives in `CoreRules`, `InterceptorRules`, `IncidentRules` or
  `BlaineRules`, which compile without any RAGE type and are unit tested.
- **A failure never kills the callout.** Natives go through `Nat.Try` by canonical name; a missing name or failed call is logged once and
  skipped.
- **Single clean-up.** `Scene` records everything a callout spawned or changed (roads closed, entities, blips, fires) and undoes it in one
  place.

## Player safety

House rule: "nothing a mod adds can kill me". `Scene.Shield` makes the player and the player's vehicle fire- and explosion-proof while
the player is near one of the callout's fires or explosions (tanker BLEVE, pileup fires), and clears only the proofs it set. Gunfire is
untouched: suspects can still shoot, which is policing.

## Interop

No AppDomain keys. Callout names are shown in the LSPDFR plugin list. INI keys keep their original names (for example
`SupercarVolee`, `RodeoUrbain`, `FourgonBlinde`, `Carambolage`) so existing settings keep working.

## Test bench

`tests/CalloutTests.cs` checks: GTA compass and looped headings (90 = west), heading difference, bail-out and carjacking rules, nitrous
only on straights, lights at night, plate and colour names, GPS error bounds, visibility at night, takeover scatter, heist
holdouts, joaat hash, pileup size and wreck spacing, START triage, tanker heating, siege tension and outcomes, county
jurisdiction, search circle growth and shrink, convoy and drop rules.

## Limitations

- Not run in an RPH game session on record (no log evidence); compatibility is shown by the catalog check and by Rage Bridge V's offline
  bind check.
- The catalog covers only members already used by the installed plugins; adding a new RAGE call means extending the catalog by hand.
- The catalog was generated with a local analysis tool that is not published.
