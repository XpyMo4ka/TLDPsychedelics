# TLD Psychedelics (`TLDPsychedelics`)

A deep, realistic pharmacology, visual fractal, and audio DSP overhaul mod for **The Long Drive (Beta + BepInEx 5 + TLD-RevaMP)**.

## Features

- **12 Native TLD World Items** (registered directly in `itemdatabase.items` with full `tosaveitemscript` saving, inventory/pockets, trunks, mounting, and TLD-RevaMP multiplayer sync):
  - **Psychedelics**: LSD-25 Blotter Tabs, Liquid LSD Dropper Vials, Psilocybin Mushrooms (`Soul Bomb` synergy)
  - **Cannabis**: Buds (Hybrid / Sativa / Indica), Rollable Joints, Glass Pipe, Glass Bong (with delayed cough & 3D smoke), Cannabis Brownie (`11-OH-THC` oral curve)
  - **Stimulants & Dissociatives**: Cocaine Pouch, Amphetamine Tablets, Crystal Pipe, Nitrous Oxide (`N2O` canisters with metallic wah-wah & psychedelic breakthrough)
- **3D World Surface Fractals & Visuals (v4.0)**:
  - Dynamic 3D surface fractalization and texture relief across nearby world/car surfaces (`25 m`), subtle tracers, gaze fixation amplification, audio synesthesia, and fullscreen CEV fractal breakthroughs at high doses.
- **Audio DSP & Multiplayer**:
  - Real-time procedural DSP (reverb, flanger, N2O wah-wah, heartbeat) and 3D vocal reactions audible to nearby peers over `TLD-RevaMP MpApi`.
- **Rare POI Stashes & F7 Control Panel**:
  - Natural rare loot stashes in buildings/POIs (~18% base rate) and an `F7` status & configuration window.

## Installation

Extract `TLDPsychedelics-4.0.0.zip` into your `The Long Drive` folder (`BepInEx/plugins/TLDPsychedelics/TLDPsychedelics.dll`), or install directly from TLD-RevaMP's in-game **Mods** browser.

## Building & Testing

```sh
dotnet build TLDPsychedelics.csproj -c Release -p:GameDir="/path/to/The Long Drive"
dotnet run --project TLDPsychedelics.Tests/TLDPsychedelics.Tests.csproj -c Release
```

## License

Licensed under the **GNU General Public License v3.0 (GPL-3.0)** — see [LICENSE](LICENSE).
