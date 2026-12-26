# Dreamlands

Xbox Dev Mode UWP frontend for browsing and launching a ROM library.

The default look is the **Cthulhu** theme: ES-DE style system carousel, gamelist, metadata panel, help bar, and Start menu, reskinned in deep-sea greens, teals, and blacks with original tentacle ornaments and fog/ripple animation.

**Linear** is the alternate theme. It uses the same layout and navigation with a charcoal ES-DE-like palette. Switch themes from **Start → UI Settings → Theme**. The choice is saved.

## Controls

- Left / Right: browse systems
- Up / Down: browse games
- A: select / launch
- B: back
- Start: main menu
- View / Back: gamelist options
- X: screensaver (systems) or media viewer (games)
- Y: toggle favorite
- LB / RB: jump 10 games
- LT / RT: first / last entry

## Setup

1. Build the UWP package for x64 (see `.github/workflows/build.yml`).
2. Sideload on Xbox Dev Mode.
3. Start → ROM Folders, add one or more ROM directories.
4. Open a system and launch a game. The first launch asks which installed emulator should handle that system.

Systems are defined in `Config/systems.json`. Each entry has an id, ROM folder name, aliases, display name, manufacturer, year, extensions, and libretro thumbnail name. Add a system by editing that file and dropping logos into `Assets/Systems/<id>/`.

Put ROMs in folders named after the system (`snes`, `psx`, `dreamcast`, and so on). Unique extensions such as `.nes` or `.sfc` still scan from a mixed folder. Shared extensions such as `.iso`, `.cue`, and `.zip` need the matching folder name.

The catalog includes NES, SNES, N64, GameCube, Wii, Game Boy, Game Boy Color, GBA, DS, 3DS, Virtual Boy, Master System, Mega Drive / Genesis, Sega CD, 32X, Saturn, Dreamcast, Game Gear, PlayStation, PS2, PSP, PS Vita, PS3, PS4, Xbox, Xbox 360, Atari 2600 / 5200 / 7800, Lynx, Jaguar, PC Engine / TurboGrafx-16, Neo Geo, Neo Geo Pocket, WonderSwan, MAME, FBNeo, DOS, ScummVM, MSX, Commodore 64, Amiga, Ports, and RPG Maker.

RPG Maker entries are detected from a game folder that contains `Game.ini` or `Game.exe`, which matches the layout expected by the Xbox RPG Maker player. Launching still depends on an installed app that can open that file type.

Box art and screenshots are fetched from the libretro thumbnail server using the ROM file name.

## Fonts

- Oxygen, SIL Open Font License (Linear theme)
- Cinzel Decorative and IM Fell English, SIL Open Font License (Cthulhu theme)

License texts are in `Assets/Fonts/`. System logo credits are in `LICENSE`.
