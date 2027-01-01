# Product

<!-- impeccable:product-schema 1 -->

## Platform

desktop (Unity 5.1.3f1 uGUI PC game MOD on Windows, developed via WSL2 Ubuntu)

## Users

The player (primarily PC desktop, mouse-driven) revisiting and replaying *Jin Yong Qunxia Zhuan X* (『金庸群侠传X』v1.0.0.4) across multiple NG+ playthroughs (周目), optimizing builds, collecting skills/Aoyis, and enjoying restored storyline content.

## Product Purpose

Remaster the 2015 mobile-originated Unity UI and assets into a cohesive, high-craft PC RPG experience via a non-destructive BepInEx/Harmony plugin (`JyxRemasterMod`), improving visual fidelity, legibility, and NG+ operational tempo without altering original game files.

## Positioning

A non-destructive, code-clean C# remaster MOD paired with Song-dynasty Gongbi (工笔) redesigned assets that upgrades *Jin Yong Qunxia Zhuan X* to modern PC usability while preserving the original Chinese wuxia spirit and classic gameplay depth.

## Operating Context

- Played primarily on a Windows PC monitor with mouse input.
- Heavy repeated interactions across NG+ rounds: managing the Squirrel Inn chest, inspecting Aoyi conditions, allocating stat points, toggling battle speed, adjusting BGM/SFX volume, and checking active side-quest locations.
- Text legibility and configurable UI font size are explicitly required alongside fast mouse tempo.

## Capabilities and Constraints

- **Runtime**: Unity 5.1.3f1 (32-bit Mono, `.NET 3.5` / C# 7.3), uGUI (`UnityEngine.UI`) created/patched at runtime via Harmony (`ModTheme` + `UiControlFactory`).
- **Language**: Original Simplified Chinese UI and story dialogue MUST be preserved (no Japanese UI translation).
- **Target Surfaces (ordered rollout)**:
  1. Options & MOD Settings (`SystemPanelUI`)
  2. Squirrel Inn Chest, Inventory & Shop (`ShopUI` / `ItemMenu`)
  3. Character Detail, Stat Allocation & Skill/Aoyi Panel (`RolePanelUI` / `ItemSkillDetailPanelUI`)
  4. Battle HUD (`BattleField` / `BattleConfigUI`)
  5. World Map HUD (`MapUI`)
- **Copyright / Repository Boundary**: Original binaries, XMLs, and assets remain strictly local; the public GitHub repo (`jinxin4869/jyx-remaster-mod`) contains original C# code and unit tests only.

## Brand Commitments

- **Existing Visual Anchor**: Batch 1–3 redesigned `512x512` item icons in Song-dynasty Gongbi brushwork on a dark ink-celadon misty wash (`#2C3737` -> `#1B2224`) framed in Plan 4 classical Chinese key-fret category borders (weapon: bronze-gold, manual: cinnabar-gold, consumable: celadon-wood, armor: oxidized silver, treasure: imperial gold-jade).
- **Hard Anti-Goals**:
  - Must NOT feel like a modern gacha mobile game or sci-fi UI; classical Jin Yong wuxia atmosphere is mandatory.
  - Must NOT cram excessive widgets or text into tight spaces; calm breathing room and scanability win over density.

## Evidence on Hand

- Live game screenshots of Options (`SystemPanelUI`), Chest (`ShopUI`), Skill/Aoyi (`ItemSkillDetailPanelUI`), and World Map (`MapUI`).
- 28 deployed `512x512` Gongbi item PNGs (`game/Mod/Items/`), 92 HD maps (`Mod/Maps/`), 27 HD battle backgrounds (`Mod/BattleBg/`), 225 HD skill icons (`Mod/Icons/`), and 33 HD world-map location icons (`Mod/UI/town/`).
- Existing layered C# codebase (`Core/`, `Logic/`, `UI/`, `Services/`, `Patches/`, `tests/`).

## Product Principles

1. **Classical Wuxia First**: Every pixel of chrome, frame, and icon belongs to the world of ink, silk, lacquer, bronze, and celadon — never generic modern flat UI.
2. **PC Mouse Tempo Without Clutter**: Reduce clicks for repetitive NG+ tasks (volume, chest sorting, batch transfer, stat allocation, speed cycling) while keeping generous whitespace.
3. **Readable at a Glance**: Crisp hierarchy, high-contrast Chinese typography, and user-adjustable text scaling so long sessions stay effortless on any PC screen.
4. **Non-Destructive & Resilient**: Every UI enhancement patches cleanly over vanilla Unity prefabs, degrades gracefully if disabled in config, and keeps all logic modular and testable.
