# AL Pregnancy

**Version 0.3.15** — a BepInEx IL2CPP pregnancy plugin for **AmanatsuLocation**.

Pregnancy progresses with game days and drives a growing belly, clothing deformation, pose response, and optional body changes based on childbirth history. Use **F1** for global settings through a compatible configuration manager and **F8** for character state and manual shape preview.

[Downloads](https://github.com/rock-1995/AL_Pregnancy.dll/releases) · [Changelog](CHANGELOG.md) · [Validation](VERIFICATION.txt)

## UI prerequisites

- **F8 panel:** install the AL IMGUI patcher from [AL BepisPlugins r21.1.4.1](https://github.com/IllusionMods/BepisPlugins/releases/tag/r21.1.4.1). Place `AL_IMGUIModule.Il2Cpp.CoreCLR.Patcher.dll` in `BepInEx/patchers/` for the panel's text fields and scroll views.
- **F1 settings (optional):** install the **IL2CPP build** of [BepInEx Configuration Manager](https://github.com/BepInEx/BepInEx.ConfigurationManager/releases), using the same AL IMGUI patcher.

## Features

- Three conception modes, per-character cycles, gestation, recovery, father tracking, and persistent birth counts.
- Four-stage belly growth with adjustable fullness, width, reach, smoothing, downward sag, and original-navel shaping.
- Pose-aware attachment, lower attachment/upper release controls, and curved height boundaries.
- Breast protection based on **actual breast physics-chain skin weights**, with smooth below-breast transitions. Sternum/chest weights do not stand in for breast physics.
- Thigh-side, thigh-bone, and localized lowest-belly/pubic guards shared by shape and pose blending.
- Clothing deformation, supported supplemental clothing slots, and skirt-chain support that releases toward the native moving hem.
- Synchronization with existing low-detail body/fluid collision meshes and Obi mesh indices.
- Optional body changes using the difference between two character cards, applied to each character's own original body and enabled clothing shape corrections.
- F8 character/debug controls, manual preview, unrestricted finite numeric shape input, and diagnostic export.
- A native character-editor **妊娠** tab with separate belly and body-progression appearance sliders.
- Optional integration with [AL Collision Plus 0.2.0](https://github.com/rock-1995/AL_CollisionPlus/releases/tag/v0.2.0) for native breast/belly contact.

## Pregnancy gameplay and F1

Conception requires a supported normal-game encounter with a live female NPC, the player as the relevant target, and vaginal internal ejaculation. Free scenes without a live save actor, anal events, and ambiguous multi-participant encounters are skipped. The plugin does not guess a father from ambiguous participants.

| Setting | Default | Behavior |
| --- | --- | --- |
| Plugin / pregnancy gameplay | Enabled | Disabling gameplay pauses pregnancy progression. |
| Conception mode | SimpleCycle | SimpleCycle, ComplexCycle, or FixedChance. |
| Residual added per event | 0.3 | Amount added per qualifying event in ComplexCycle or while pregnant in any mode. |
| Gestation | 280 days | Changes preserve normalized pregnancy progress. |
| Daily variation | 0% | Independent per character and game day. |
| Recovery | 180 days | Post-birth cooldown; 0 disables it. |
| Growth milestones | 0 / 20 / 45 / 70 / 100% | First four configurable; linear growth within each stage. |

**SimpleCycle:** default cycle length is 28 days. Days 8–19 use normal chance (5%); days 12–16 use danger chance (50%) and take priority. Other days use safe chance (0%). Cycle intervals and probabilities are configurable.

**FixedChance:** a fixed probability per qualifying event, 30% by default.

**ComplexCycle:** qualifying events add residual and conception is checked during daily cycle processing. The default base chance is 30%. Egg viability is 1 on ovulation day (day 14 by default), 0.5 the next day, and 0 otherwise. Conception chance multiplies the base chance, residual amount, and egg viability.

Conception preserves existing residual. The cap starts at 1 and drops linearly to 0.5 over pregnancy. Each game day retains 75% by default and clears any amount below 0.1 after decay. Delivery clears residual.
Daily gestation advance is `(1 / gestationDays) × (1 + random[-1, 1] × variationFraction)`. Birth completion updates birth count and starts recovery. Setting full term in the debug panel is processed by the next game-day advance.

## F8: character state and manual shape

### Character/debug panel

Select a character to inspect pregnancy progress, day, recovery, cycle, conception chance, father, and birth count. Debug actions can force conception, clear pregnancy/recovery, set day or progress, jump to full term, and reset cooldown. These actions change gameplay state. **Save through the game's normal save menu to persist them.**

### Manual shape panel

1. Open a female character in the creator or scene. Only visible high-detail female characters are listed.
2. Select the character and enable preview.
3. Move **Growth stage** between 0 and 1; adjust shape, attachment, protection, clothing, and navel controls.
4. For an exact value, type in its numeric field and click **Apply**. Slider ranges are suggestions; finite values outside them are accepted and are not clamped merely by displaying the slider.
5. Use **Reset / restore meshes** to stop preview and restore the original meshes.

Manual preview does not change pregnancy, birth count, or saved gameplay state. **Default shape** resets to this version's built-in parameters; **Full-term shape** also sets growth to 1. Navel presets and **Rebuild shape** help visual checking. Optional card-based body progression is suspended while manual preview is active.

### Shape, curvature and protection

| Control / JSON key | Default | Effect |
| --- | --- | --- |
| Forward fullness / `growthFullness` | 1.10 | Controls how far the belly projects forward. Lower values reduce forward fullness; width has its own control. |
| Height boundary arc / `heightBoundaryArc` | 0.8 | Above the full-term belly center, bands arch upward at the center; below it, they dip downward. 0 gives straight bands. Higher positive values increase side-to-center curvature. |
| Breast guard × physics weight / `breastGuard` | 1 | Multiplies summed actual breast-physics-chain weights; restore amount is clamped to 0–1. |
| Below-breast guard width / `lowerBreastGuardWidth` | 0.2078125 | Smooth protection width below the breast boundary, relative to torso span. 0 disables this transition. |
| Thigh side guard speed / `thighGuardSpeed` | 1.225 | Lower-side protection curve; 0 disables it. |
| Thigh bone guard / `innerThighGuardStrength` | 0 | Additional thigh-weight protection, off in the accepted preset. |
| Thigh transition width / `thighGuardWidth` | 0.2484375 | Smooths the thigh guard transition. |
| Lowest belly / pubic guard / `bottomGuardStrength` | 0.00625 | Localized protection at the very bottom of the abdomen, including pubic-weight influence. |
| Lowest belly guard width / `bottomGuardWidth` | 0.171875 | Lowest-belly transition width relative to torso span. |
| Belly sag / `bellySag` | 2.5 | Independent downward belly shift. |
| Surface slide / density / `sagStrength` | 1.0625 | Legacy surface-motion/density control, separate from downward sag. |

**One shared arc control drives both upper and lower bands.** Lower start, transition width, and curve bias control where/how the lowest abdomen attaches to the virtual belly pose; they do not independently set the geometric arc. The arc uses a fixed full-term center for the current shape settings, so its direction does not change as pregnancy advances or the character bends.

Breast ownership comes from Magica breast spring roots and descendant skin bones. At strength 1, weight 0.3 gives a base restore amount of 0.3, and weight 1 gives full protection. Fully protected vertices retain original geometry and native physics motion. Smooth transitions and seam handling share protection across body parts and nearby clothing.

Breast protection is enabled by default; optional upper-bone filtering and upper-field fade are disabled. The supplied preset contains all **81** current shape defaults. Older JSON fields retained only for compatibility may be ignored by the current growth kernel; use the active F8 controls for tuning.

## Saving settings and gameplay state

### Native character-editor appearance controls

The **妊娠** tab adds **お腹** (belly) and **体型** (body progression), each from 0 to 1. These change appearance without directly changing pregnancy progress or birth count. In an in-game character edit, confirm the edit and use the normal game save to keep it; cancelling the edit does not commit it. In the standalone creator, these controls are previews and are not written into character cards.

Pregnancy progression, birth-history changes, and relevant growth/body settings publish updated appearance values. The existing F8 preview remains a separate temporary preview.

### Files and persistence

| Data | Location | Persistence |
| --- | --- | --- |
| F1 global settings | `BepInEx/config/local.al.pregnancy.preview.cfg` | BepInEx configuration. |
| Belly preset | `BepInEx/config/ALPregnancy_belly.json` | Loaded at startup; explicit values override defaults. |
| F8 shape edits | Running session | Live only; use the belly preset to retain edits across sessions. |
| Pregnancy state and appearance values | `<native-save-path>.alpregnancy.json` | Format v4; written alongside the selected native save when the game saves. |
| Diagnostic export | `BepInEx/plugins/AL_Pregnancy/diagnostics/latest-mesh.json` | **Write diagnostic log** exports settings and mesh data. |

Values in the belly preset override the built-in defaults. To set only forward fullness persistently, edit `vtx.growthFullness` in that file; the current default is `1.10`.

To retain a tuned F8 shape, export diagnostics, copy the exported `settings` object into the preset's `vtx` object, preserve its wrapper (`version: 5`, `startDay: 40`), and save it at `BepInEx/config/ALPregnancy_belly.json` before restarting. The shipped preset shows the full format. `startDay` is retained for compatibility; it is not the current F1 growth schedule.

Pregnancy state belongs to its matching native save. Debug changes persist when you save through the game; a mismatched or damaged sidecar is rejected and reported in the BepInEx log.

Older v1–v3 sidecars migrate in memory and are written as v4 on the next normal save. Keep a paired backup of the native save and its sidecar before upgrading from 0.2.x. **0.2.44 cannot read a v4 sidecar**; downgrading to that version requires a compatible paired backup.

## Optional body changes: template cards

The release includes a default pair of female AmanatsuLocation character cards. Keep them beside the DLL, or replace both with your own **valid female character-card PNGs**, not ordinary screenshots:

```text
BepInEx/plugins/AL_Pregnancy/
  AL_Pregnancy.dll
  base.png
  reference.png
```

Create a base card, edit a copy's desired body properties in the creator, and save it as the reference. Keep unrelated properties identical. The plugin applies `reference − base` to each character's own original body; it does not replace the face, outfit, or identity. Missing/unreadable templates disable this feature while belly deformation continues. Replacing the supplied pair changes the body-difference target.

Animation contact positions and chest-size animation parameters follow these body changes automatically, including after F8 pregnancy-progress edits and motion switches. No separate contact setting is required.

Supported values: 42 body-shape channels; breast softness/weight; areola size; upper-arm, belly, waist, hip, and thigh softness; nipple color.

The default full-change count is **5 births**. For completed births `B`, current pregnancy progress `P` (0 when not pregnant), and count `N`, progress is `min(1, (B + P) / N)`. The first pregnancy therefore contributes up to 20% with default settings; completed births retain their contribution afterward. `N <= 0` means immediate full change.

F1 creator-value limits default to **0 / 100**, accept unrestricted integers, and are internally ordered if reversed. Limits apply to changed channels. Nipple-color progress is capped at **0.85**: `min(bodyProgress, 0.85)`, not `bodyProgress × 0.85`; 0 disables color change. Template files and original saved character data are not rewritten by this visual application.

## Clothing, skirts, and collision

Supported garments follow the body field, including supplemental `add_etc`, `add_arm`, and `add_leg` slots. Recognized CPU-unreadable garments, including pantyhose waist/abdomen panels, use private readable copies reconstructed from original GPU buffers. These copies are reused while their mesh lease remains valid. Failed readback and unsupported unreadable blend-shape meshes stay unchanged and log `[Clothing] Cannot read`. Acquiring a mesh may briefly synchronize the GPU during outfit changes.

Native clothing changes are collected at the completed character update, retaining unchanged garments and bindings. If the game replaces a garment's `sharedMesh`, the plugin rebuilds that garment's binding so it continues following the body pose.

Skirts use native chain hierarchy, support/release zones, and per-influence bind compensation. Lower hems retain native bone response; no separate skirt setup is needed in F8. Free accessories are not automatically treated as garments. Third-party outfits can still need individual compatibility work.

Low-detail collision meshes use their own skin weights with shared deformation/pose logic; existing Obi cache/index synchronization remains in place. This updates existing collision surfaces, not a guarantee of intersection-free animation or fluid behavior in every outfit and pose.

**AL Collision Plus 0.2.0 is optional.** When installed, its native breast physics can request current belly collision inputs even while the game's liquid collision helpers are inactive. This bridge does not enable those helpers or submit extra liquid meshes; fluid contact continues through the existing native SkinnedCollisionHelper/Obi path. Use Pregnancy 0.3.4 or later with Collision Plus 0.2.0. The native sphere/capsule contact envelope differs from the older triangle-based Collision Plus solver.

## Troubleshooting and validation limits

- **F8 missing:** check the plugin entry in the BepInEx log and the configured panel key.
- **F1 missing:** use a compatible configuration manager; F1 is not supplied by this DLL alone.
- **No preview character:** show a high-detail female character in the creator or scene.
- **Old defaults:** existing belly JSON takes priority. **Default shape** resets the session; edit the preset to change future launches.
- **No template changes:** check card names/location/format, turn off manual preview, and inspect gameplay pregnancy/birth state and the log.
- **Skipped/clipping garment:** inspect the log and compare without that outfit; readback does not support every mesh type.
- **Unexpected pose deformation:** compare neutral/problem poses with identical settings and export diagnostics for local investigation. Review exports before public sharing because they contain character geometry.

See [Validation](VERIFICATION.txt) for tested coverage and [Changelog](CHANGELOG.md) for version history.

## Build and test

Requires Windows, **.NET SDK 10**, and local BepInEx/game interop assemblies. The plugin targets .NET 6; tests target .NET 6 or 10. Tests also use **PowerShell 7** and **Python 3** to extract small methods from the current production source. Game, Unity, Obi, BepInEx, and IL2CPP assemblies are not included. The first build may restore framework reference packs.

```powershell
./Build.ps1 -GameDir 'D:\Games\AmanatsuLocation'
./Test.ps1 -GameDir 'D:\Games\AmanatsuLocation'
```

The build prefers `BepInEx/interop-AmanatsuLocation/interop`, otherwise `BepInEx/interop`; override with `-InteropDir` on Build.ps1. Alternatively use `dotnet build src/AL_Pregnancy.csproj -c Release -p:GameDir="D:\Games\AmanatsuLocation"`, or set `AL_GAME_DIR`. Output: `src/bin/Release/net6.0/AL_Pregnancy.dll`.

Test.ps1 runs sixteen offline suites covering breast ownership/axis behavior, unrestricted inputs, shape/gameplay/defaults, collision caches, readiness, mesh lifetimes, clothing readback, skirts, body changes, appearance saves/migration, cached correspondence, native clothing notifications, and garment classification. Main tests need local BepInEx.Core; other suites use test doubles or pure managed code. Full game-geometry captures are not distributed or required. Optional asset replay needs a separately supplied matching fixture.

## Repository layout

- `src/`: plugin runtime.
- `presets/`: complete accepted shape defaults.
- `templates/README.md`: optional body-card setup.
- `tests/`, `*-tests/`, `test-support/`: offline regressions and test doubles.
- `VERIFICATION.txt`: validation scope and limitations.

Prebuilt binaries belong in Releases. The selected template pair is in `templates/`; full diagnostic captures, saves, and local configuration are excluded.

