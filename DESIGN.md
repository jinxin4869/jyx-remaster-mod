# Design System — World A: 宋版書閣 · 宣紙墨韻 (Song-Edition Woodblock & Xuan-Paper Remaster)

<!-- impeccable:design-schema 1 -->

> **Living Specification (`v0.9.21`)**: Single source of truth for `JyxRemasterMod`'s visual world, Unity 5.1.3f1 uGUI engineering tokens, surface-by-surface rules, asset pipelines, and lessons captured from `/impeccable` Design Director audits.

---

## 1. Visual World & Thesis
- **Committed World**: Song-dynasty woodblock martial manuals (`宋刻本`) paired with Song Gongbi (`工笔`) ink-celadon artwork, antique bronze/rosewood frames, and cinnabar woodblock seals (`朱印`).
- **Role in Gameplay**: Operates as a calm, high-contrast PC mouse-driven tactical RPG interface that elevates *Jin Yong Qunxia Zhuan X* (`v1.0.0.4`, 2015 mobile-origin Unity UI) without erasing its classical Chinese wuxia identity or Simplified Chinese text.
- **Hard Anti-Goals**:
  - No modern gacha gloss, neon glow, or cluttered 3-column walls of widgets.
  - No clashing stock clipart (e.g., yellow envelopes, blue floppy icons, glossy yellow mobile buttons).
  - No generic web-dashboard text pills slapped over battle sprites (combat status must use compact SRPG iconography/seals).
  - No floating always-on-top HUD buttons that collide with modal `X` close buttons or character portraits.
  - No bright yellow/cyan vanilla rich-text tags left un-normalized on bright Xuan paper.
  - No heavy cel-shaded anime outlines on Gongbi character portraits.

---

## 2. Color Palette & Contrast Rules (Synced 1:1 with `ModTheme.cs`)

### 2.1 Core World A Tokens

| Category | Token (`ModTheme`) | Hex | Unity RGBA | Usage |
| :--- | :--- | :--- | :--- | :--- |
| **Surface** | `XuanPaper` | `#E6DAC0` | `(0.902, 0.855, 0.753, 0.94)` | Primary panel & reading surface (`0.97` alpha on battle hover tooltips) |
| **Surface** | `XuanPaperSub` | `#DCCEB2` | `(0.863, 0.808, 0.698, 0.93)` | Inset cards, memo rows, footer strips |
| **Surface** | `ScrimDark` | `#1A140F` | `(0.102, 0.078, 0.059, 0.46)` | Full-screen backdrop wash behind modals (`0.72` on sub-modals) |
| **Surface** | `ChromeInk` | `#221C16` | `(0.133, 0.110, 0.086, 0.93)` | Top/bottom bars, `返回游戏`, dark utility pills |
| **Border** | `BronzeOuter` | `#58422A` | `(0.345, 0.259, 0.165, 0.95)` | Outer `2px` frame border on Xuan paper |
| **Border** | `GoldInner` | `#B89254` | `(0.722, 0.573, 0.329, 0.88)` | Inner `1px` hairline rules, buff seal frames, badge borders |
| **Accent** | `CinnabarSeal` | `#9E3A2D` | `(0.620, 0.227, 0.176, 0.96)` | Primary CTA (`存档`), active pills, debuff seals, corner brackets, alert badges |
| **Accent** | `CeladonAction` | `#3A564C` | `(0.227, 0.337, 0.298, 0.96)` | Secondary CTA (`读档`, `立绘切换`), buff seals, in-progress badges |
| **Accent** | `WalnutNeutral` | `#443628` | `(0.267, 0.212, 0.157, 0.95)` | Neutral CTA (`主菜单`), overflow badges, inactive frames |
| **Text (Light BG)** | `InkTextPrimary` | `#261E16` | `(0.149, 0.118, 0.086, 1.00)` | Body & label text on Xuan paper (Contrast > 11:1) |
| **Text (Light BG)** | `InkTextSecondary` | `#5E4E3C` | `(0.369, 0.306, 0.235, 1.00)` | Captions, metadata, secondary stats, effect hints (> 5.2:1) |
| **Text (Light BG)** | `CinnabarHeading` | `#8A2E24` | `(0.541, 0.180, 0.141, 1.00)` | Section titles, `完成度`, alert headings (> 6.5:1) |
| **Text (Dark BG)** | `IvoryText` | `#F6EEDA` | `(0.965, 0.933, 0.855, 1.00)` | Labels on dark ink, rosewood, cinnabar, and celadon surfaces |
| **Text (Dark BG)** | `ParchmentMutedText` | `#DACFB9` | `(0.855, 0.812, 0.725, 0.92)` | Inactive tab & inactive segmented pill text |
| **Controls** | `TrackBackground` / `FillActive` | `#362B21` / `#B0722D` | `(0.212, 0.169, 0.129)` / `(0.690, 0.447, 0.176)` | Volume slider track and warm amber-gold active fill |
| **Controls** | `CheckboxUncheckedBg` / `CheckboxCheckedBg` | `#D8C8A8` / `#A8382B` | `(0.847, 0.784, 0.659)` / `(0.659, 0.220, 0.169)` | Toggle backing paired with procedural ivory checkmark (`GetCheckmarkSprite()`) |

### 2.2 Xuan-Paper Rich-Text Contrast Normalization (Mandatory)
Vanilla UI embeds Unity rich-text tags designed for dark/muddy backgrounds (`<color='yellow'>`, `'cyan'`, `'green'`, `'red'`). On bright Xuan paper (`#E6DAC0`), raw yellow/cyan fail WCAG contrast (< 2:1).
- **Detail & Sect Panels (`AoyiPatches.NormalizeXuanPaperRichText`)**: Automatically remaps yellow -> deep ochre-gold, cyan -> deep teal-jade, bright green -> forest jade, and strips muddy black `Outline`/`Shadow` components from dark-ink prose.
- **Battle Hover Tooltip (`BattleHudLogic.FormatXuanPaperTooltipBuffText`)**:
  - Debuffs: `#9E2B22` (deep cinnabar, > 6:1 contrast on `#E6DAC0`).
  - Buffs: `#225C44` (deep celadon-jade, > 7:1 contrast on `#E6DAC0`).
  - Effect hints: `#5E4E3C` (`InkTextSecondary`).

---

## 3. Typography, Global Text Scale & Calligraphy Discipline
- **Font Family**: Inherit the game's bundled Simplified Chinese font from active scene `Text` components (zero external font shipping in the DLL). All original Simplified Chinese dialogue and terminology are preserved verbatim.
- **Global Text Scale (`UiTextScaleCalculator` + `UiDisplaySettingsService`)**:
  - `标准 (0)`: `1.00x` (vanilla baseline)
  - `较大 (1)`: `1.15x` (recommended default for 1080p–1440p PC monitors)
  - `超大 (2)`: `1.28x` (maximum legibility; clamped safely to `[12, 48]` per container cap so headers/footers never overflow card bounds)
  - Wired across `SystemPanelUI`, `DialogUI`, `ItemSkillDetailPanelUI`, `LogMenu`, `AchievementPanelUI`, `TeamRoleItemUI`, and `BattleResultPanel`.
- **Tab Calligraphy Parity Rule** (from Audit #2):
  - When adding a custom tab beside vanilla brushed-calligraphy image tabs (e.g., `江湖历练` / `我的成就` / `武学精通`), NEVER use flat system sans-serif text inside the button. Author a matched brush-calligraphy sprite (`ui_tab_jianghubeiwang.png`, `294×76`, ivory-gold-to-copper gradient + dark ink outline + subtle outer halo) and place dynamic counts in a separate `24×24` top-right cinnabar corner badge.

---

## 4. Frame, Control & Component Grammar
- **Double Key-Fret Frame (`UiControlFactory.CreateXuanPaperCard`)**: Outer `2px` antique bronze border (`#58422A`), inset `6px` inner `1px` antique gold hairline (`#B89254`), and `18×3px` cinnabar L-corner brackets (`#9E3A2D`) when procedural fallback is used; overridden seamlessly by custom PNG skins in `Mod/UI/Skins/`.
- **Layout Rhythm**: Maximum 2 balanced columns per modal panel; `54px` vertical row rhythm for Options settings; generous header clearance and non-overlapping bottom action bar.
- **Segmented Pills (`UiControlFactory.CreateSegmentedRow`)**: Equal-width compact buttons (`#9E3A2D` active + `#F6EEDA` text; `#342A22` inactive + `#DACFB9` text) used for discrete presets (`文字大小`, `战斗倍速`, `周回经验`, `箱子排序`, `奥义优先`, `每次加点 +1/+5/+10`).
- **Sliders**: Dark walnut track (`#362B21`) with antique gold border, amber-gold fill (`#B0722D`), ivory handle (`#F6EEDA`), and dark-ink percentage readout; muted gray-bronze tint when toggle is OFF.
- **Circular Close Button (`ui_close_btn.png`)**: Unified bronze-cinnabar circular `X` (`78×78` on full panels, `60×60` on compact popups/modals) replacing vanilla jagged red brush `×` across all modals.
- **Rosewood Tab Plaques (`role_tab_plaque.png`)**: Whenever replacing vanilla sprites that had text baked into the art (such as `RolePanel/Buttons/*`), inject centered bold `Text` (`JyxMod_TabLabel`) with dark ink outline/shadow and active-tab brightness/gold highlight (`#FFE07A` active vs `#D6C2A1` + `0.76` frame tint inactive).

---

## 5. Surface-by-Surface Specifications (All 9 Surfaces)

| # | Surface (Unity Class) | Key Visual & Functional Specification | Status |
| :-: | :--- | :--- | :-: |
| **S1** | **Options & MOD Settings** (`SystemPanelUI`) | Centered `1012×366` 2-column World A card (`panel_options.png`). Left: `系统与音频` (5 toggles + BGM/SFX sliders). Right: `重制版设定 (MOD)` (5 segmented rows + live round-EXP footer note). Bottom: unified walnut/celadon/cinnabar buttons (`主菜单` / `读档` / `存档`). Top-right: `立绘切换 (N)` button opening the `920×530` paged 4×2 Portrait Variant Gallery modal (with live previews, `< 版1 / 版2 >` toggles, 1-click batch switches, and `Mod/portrait_variants.txt` persistence) beside `返回游戏`. | **Done (`v0.9.9`)** |
| **S2** | **Squirrel Inn Chest, Inventory & Shop** (`ShopUI` / `ItemMenu`) | `panel_item_menu.png` + `ui_close_btn.png`. Bottom-right sort switcher (`品类·稀有` / `稀有度` / `名称`), 1-click toggle deposit/withdraw, `一键全取` button, unified `Esc` closing (`MessageBox -> ItemDetail -> Exit`). Defensive `Shop.GetAvaliableSales()` guard + `元宝` currency conversion. | **Done (`v0.9.12`)** |
| **S3** | **Character Sheet & Stat Popup** (`RolePanelUI` / `LeftPointPanelUI`) | `panel_role.png` + `ui_close_btn.png`. Five `role_tab_plaque.png` tabs with injected `属性/装备/技能/天赋/列传` labels & active-tab highlight. Four custom engraved octagonal equipment slots (`equip_slot_wuqi/fangju/shipin/jingshu.png`). Batch `+1/+5/+10` (`Shift`/`Ctrl`) allocation. `LeftPointPanel` skinned with `panel_item_menu` + `60×60` `ui_close_btn`, split top header (`_suggest` left at `x=-190` / `每次加点` right at `x=+218`, zero overlap). Compact `换立绘` button above portrait ring when viewed hero/companion has `_v2+` portrait files. `TianfuPanel` & `RolePanel` `ScrollRect.scrollSensitivity` boosted to `40f` (from Unity's `1f` default) + `TianfuText` Xuan-paper rich-text contrast normalization (`yellow/cyan/blue` remapped & muddy outlines stripped). | **Done (`v0.9.13`)** |
| **S4** | **Item / Skill / Aoyi Detail** (`ItemSkillDetailPanelUI`) | `panel_detail.png` + `ui_button_primary/secondary` + `ui_close_btn`. Xuan-paper rich-text contrast pass. Derived Aoyi list with live `(√)/(×)` condition checks, effective trigger probability, and 1-click pin toggle. **`v0.9.20` Impeccable Rarity Display & R11+ 6-Slot Affix Expansion**: Plan 4 key-fret icon frames stay un-bordered; 0-slot commons stay quiet (zero stamp noise); 1–6-slot equipment shows a single top-right woodblock seal stamp (`精/良/稀/绝/神`, matching `v0.9.12` Battle HUD grammar) + Xuan-paper mineral-pigment title hues (`+N` suffix & `词条 X/6`). | **Done (`v0.9.20`)** |
| **S5** | **Achievement, Mastery & Jianghu Memo** (`AchievementPanelUI`) | `panel_item_menu.png` + `ui_close_btn.png`. Four evenly spaced `176×50` `ui_button_secondary` tabs (`x = -345, -135, +75, +285`): `江湖历练`, **`我的成就`** (upgraded in `v0.9.16` to filterable `全部/未获得/已获得` 2-column clickable list with bottom Xuan-paper condition/hint card, deep cinnabar `完成度`, and 118 total registered achievements including 9 previously hidden titles), **`武学精通`** (polished in `v0.9.21` with bronze icon frames, corner `Lv` woodblock badges—cinnabar+gold at Lv20+ vs celadon+ivory—dark ink titles shifted below icon bounds, and `scrollSensitivity=40`), and **`江湖备忘`** (`ui_tab_jianghubeiwang.png` calligraphy + top-right `24×24` cinnabar count badge). | **Done (`v0.9.21`)** |
| **S6** | **Dialogue, Choice & Sect Selection** (`DialogUI`, `SelectPanel`, `MenpaiSelectUI`) | `dialog_frame.png` with safe wrap bounds (`pos=(73,-222) size=(630,132)`) + `dialog_head_frame.png`. `SelectPanel` uses `panel_item_menu` + `ui_close_btn`. `MenpaiSelectUI` uses `panel_item_menu` + `dialog_head_frame` + centered `168×56` `ui_button_primary` (`确定`) + `+56px` left margin clearance past circular portrait ring equator + crisp ink text. | **Done (`v0.7.5`)** |
| **S7** | **Save / Load** (`SavePanelUI`) | `panel_item_menu.png` + `ui_close_btn.png`. Expanded from 6 to **24 manual slots** (`存档1〜存档24`, `save0.xml〜save23.xml`, configurable up to 50) + atomic `.tmp/.bak` writes + portable `Save/global_backup.xml` cross-PC auto-sync. | **Done (`v0.9.10`)** |
| **S8** | **Battle HUD** (`BattleField`, `BattleConfigUI`, `BattleSprite`) | Top-right compact 2-boost speed pill (`1.8x` / `» 3.0x` / `» 4.5x`) in translucent dark ink + antique gold double border directly under `加速`. **Mix 1+3 Seal-Stamp Vertical Strip** (`JyxMod_SealTallyContainer` parented directly inside `_bg` at `x=+34, y=+12`): `20×18` crimson/celadon 1-character Song seals (`伤/内/毒/晕/回/攻/防/速`) + `9×10` bottom-right dark-ink turn pip (max 3 + `+N`), zero occlusion of names, HP/MP bars, turn arrows, or sprites. **Opaque World A Xuan-paper hover tooltip** (`alpha 0.97`, nested `Canvas` with `sortingOrder=50`, `16×14px` padding, auto-width `>=296px` / `>=344px` preventing single-line `生命/内力` wrap, dynamic `preferredHeight + 30px`) listing full buff name, level, remaining turns, and concise 1-phrase effect explanation. Unified `Esc` modal closing. | **Done (`v0.9.13`)** |
| **S9** | **Team, Role Select, Battle Result & Log** (`TeamPanelUI`, `RoleSelectMenu`, `BattleResultPanel`, `LogMenu`) | `panel_item_menu.png`, `panel_team_card.png`, `ui_button_primary.png`, `ui_close_btn.png`, and global text scaling across all panels. | **Done (`v0.7.2`)** |

---

## 6. Custom UI Skin Asset Catalog (`Mod/UI/Skins/` — 16 PNGs)

| File (`Mod/UI/Skins/`) | Target UI Element | Notes |
| :--- | :--- | :--- |
| `panel_options.png` | `SystemPanelUI` World A card | Full Xuan-paper + rosewood/bronze frame |
| `panel_item_menu.png` | `ItemMenu`, `TeamPanel`, `SavePanel`, `LogPanel`, `AchievementPanel`, `SelectPanel`, `MenpaiSelect`, `LeftPointPanel`, `PortraitGallery` | Primary shared Xuan-paper modal frame & universal fallback |
| `panel_detail.png` | `ItemSkillDetailPanel/_bg` | Detail modal Xuan-paper frame |
| `panel_role.png` | `RolePanel/_bg` | Character sheet background |
| `panel_team_card.png` | `TeamRoleItem/_bg` | Vertical Xuan-paper character card |
| `dialog_frame.png` | `DialogPanel/_dialogBoxbg` | Dialogue scroll box (safe text rect `630×132` at `(73,-222)`) |
| `dialog_head_frame.png` | `DialogPanel/_headbgKuang`, `MenpaiSelectUI` portrait ring | Circular carved rosewood & bronze-gold ring (transparent center) |
| `role_tab_plaque.png` | `RolePanel/Buttons/*` | Octagonal rosewood plaque (paired with injected `JyxMod_TabLabel`) |
| `equip_slot_wuqi.png` | `RolePanel/WuqiButtonObj` | Engraved dark octagonal weapon slot |
| `equip_slot_fangju.png` | `RolePanel/FangjuButtonObj` | Engraved dark octagonal armor slot |
| `equip_slot_shipin.png` | `RolePanel/ShipinButtonObj` | Engraved dark octagonal accessory slot |
| `equip_slot_jingshu.png` | `RolePanel/JingshuButtonObj` | Engraved dark octagonal manual slot |
| `ui_button_primary.png` | `确定`, `出战！`, `ConfirmButton` | Cinnabar lacquer primary CTA plaque |
| `ui_button_secondary.png` | `江湖历练`, `我的成就`, `武学精通`, `江湖备忘`, `立绘切换`, `ConfirmButton2` | Dark rosewood/bronze secondary plaque |
| `ui_close_btn.png` | All modal close buttons | Circular bronze-cinnabar `×` (`78×78` full / `60×60` compact) |
| `ui_tab_jianghubeiwang.png` | `AchievementPanel` Tab 4 (`江湖备忘`) | `294×76` brushed gold-copper calligraphy matching vanilla tabs |

---

## 7. Art Direction & Asset Pipeline Standards (Locked)
- **Art-Tool Split (User-Locked)**:
  - **Character Portraits (`Mod/Heads/`)**: **Nano Banana (Gemini)** in Classical Song-Dynasty Gongbi & ink-wash style (no thick anime outlines, soft mineral pigments, pure `#FFFFFF` background -> `512×512` RGBA edge-connected flood-fill transparent cutout with `0.8px` alpha feather). Optional alternate portraits drop in as `<key>_v2.png` (`_v3.png`, ...) and auto-register in the `立绘切换` gallery.
  - **Weapons / Items (`Mod/Items/`)**: **GPT** in Song Gongbi on dark ink-celadon misty wash (`#2C3737 -> #1B2224`), centered (optional `1.22×` zoom for slender diagonal blades), composited to `512×512` with `apply_item_frame.py` **Plan 4** Chinese key-fret category borders:
    - `weapon`: Antique bronze-gold (`#C49E5C`)
    - `manual`: Cinnabar lacquer & gold (`#BA624E`)
    - `consumable`: Muted celadon jade & warm wood (`#84A886`)
    - `armor`: Oxidized silver-iron (`#A4B0BE`)
    - `treasure`: Imperial gold-jade (`#D4B266`)
- **HD Maps, Battle BGs, Skill Icons & Town Icons**: `Real-ESRGAN` 2× (`93/93` maps, `27/27` battle BGs, `225/225` skill icons, `33/33` town icons — all 100% complete).
- **2× HD Battle Sprites & Skill VFX (`Mod/BattleSprites/`)**: All **213 / 213** `SpriteAtlasTexture-*` atlases (`98` characters + `115` skill/Aoyi VFX) upscaled with `RealESRGAN_x4plus_anime_6B.pth` (`fp16`) + 6-iteration RGB alpha-dilation (eliminating bilinear black fringes), loaded on demand via `BattleSpriteHdPatches` with a bounded **24-atlas LRU cache** (safe for 32-bit x86 RAM) and exact `BattleSpriteRectMath` trimmed-rect/pivot/PPU scaling. **Per-role recolored atlases (`Mod/BattleSprites/CustomRoles/`)**: 3 dedicated guest-hero variants (`yuwenyi_atlas.png`, `yuwenyi_boss_atlas.png`, `dongfangweiming_atlas.png`) swapped per-role via `MaterialPropertyBlock` (`CustomRoleAtlasPatches.cs`) without touching shared vanilla characters.
- **Complete Remastered Icon & Portrait Counts (`v0.9.21`)**: `Mod/Items/` **115** Plan 4 framed PNGs (all vanilla extracted items + Saber expansion + `T_baizhanxiamingpei.png`), `Mod/Heads/` **79** portraits (incl. 6 guest heroes: `宇文逸` ×2, `东方未明` ×4), `Mod/UI/Skins/` **16** skins, `Mod/Maps/` **93**, `Mod/BattleBg/` **27**, `Mod/Icons/` **225**.

---

## 8. Consolidated `/impeccable` Design Audit Log & Engineering Guardrails

### 8.1 Audit #1 (`v0.6.3` Baseline — Nielsen Score 28/40 → Resolved in `v0.7.0–v0.9.0`)
- **Findings Resolved**:
  1. Inconsistent yellow glossy buttons & jagged red `×` close buttons -> Unified `ui_button_primary/secondary` & `ui_close_btn` across all modals (`v0.7.0–v0.7.5`).
  2. Unreadable yellow/cyan rich-text on Xuan paper -> `AoyiPatches.NormalizeXuanPaperRichText` (`v0.7.0`).
  3. Unscaled text on secondary screens under `超大` mode -> Extended `UiDisplaySettingsService` to `LogMenu`, `AchievementPanelUI`, `TeamRoleItemUI`, `BattleResultPanel` (`v0.7.2`).
  4. 32-bit texture memory growth across long multi-map sessions -> Bounded 12-item LRU for large maps/BGs + 24-item LRU for HD battle atlases (`v0.7.0`, `v0.9.7`).
  5. Missing keyboard escape & battle speed cycling -> Unified `Esc` closing + 2-boost speed pill (`v0.9.0`).

### 8.2 Audit #2 (`v0.9.8–v0.9.12` Live Screenshot Audits — Resolved)
- **Floating `江湖备忘` colliding with modal `X` buttons** (`v0.9.7`) -> Removed floating BigMap overlay; integrated cleanly as Tab 4 inside `AchievementPanelUI` (`v0.9.8`) with matching calligraphy sprite `ui_tab_jianghubeiwang.png` & corner count badge (`v0.9.11`).
- **Blank `RolePanel` 5 tab plaques** (`v0.9.7`) -> Vanilla baked text into sprites; injected centered gold-ivory `JyxMod_TabLabel` + active tab highlight (`v0.9.8`).
- **`LeftPointPanel` header text overlap & unskinned ink bar** (`v0.9.7`) -> Split top header (`_suggest` left / `每次加点` right) + `panel_item_menu` & `ui_close_btn` (`v0.9.8`).
- **`AchievementPanel` unreadable yellow `完成度`** (`v0.9.7`) -> Remapped to `ModTheme.CinnabarHeading` (`v0.9.8`).
- **Battle Overhead Buff HUD critical failure (Nielsen 6/24 in Audit #2)** (`v0.9.7`):
  - *Root cause 1 (Coordinate space mismatch)*: `NameText`/`HpSlider`/`MpSlider` live under `_bg` (`y = +35` in `Canvas`), whereas `BuffText` lived directly under `Canvas`, causing `BuffText` to land dead-center over HP bars and names.
  - *Root cause 2 (Oversized web-badge grammar)*: Unclamped `20px` font + wide `230px` dark text boxes (`易伤1(4) 内伤3(3)`) spanned 2.5 tiles and broke SRPG readability.
  - *Root cause 3 (Tooltip Z-order bleed-through)*: Semi-transparent hover tooltip allowed neighboring units' buff pills to show straight through the text.
  - *Resolution (`v0.9.12`)*: Replaced with **Mix 1+3 Seal-Stamp Vertical Strip** parented strictly inside `_bg` (`20×18` crimson/celadon 1-char Song seals + corner turn pip right of HP/MP bar) + **opaque World A Xuan-paper hover tooltip** (`alpha 0.97`, nested `Canvas` at `sortingOrder=50`) with full buff name, turns, and 1-phrase effect explanation.

### 8.3 Permanent Unity 5.1 uGUI Engineering Guardrails
Every future UI patch in `JyxRemasterMod` MUST verify these 6 invariants before shipping:
1. **Verify exact prefab parenting before computing `anchoredPosition`**: Inspect scene hierarchy (`level1` / `level2` / `resources.assets`) so injected overlays share the same parent `RectTransform` as the element they align to.
2. **Never use `Image.raycastTarget`**: Unity 5.1.3f1 does not have `Graphic.raycastTarget`; use `CanvasGroup { blocksRaycasts = false; interactable = false; }` for non-blocking overlays.
3. **Never let transparent world-space tooltips bleed through**: Modal/hover overlays rendered above world-space unit canvases MUST use high-opacity Xuan paper (`alpha >= 0.95`) and `Canvas { overrideSorting = true; sortingOrder >= 50; }`.
4. **Always check baked-text sprites before skin-swapping**: When replacing vanilla button sprites, verify whether labels were `Text` children or baked pixels, and inject matched `Text` or calligraphy sprites accordingly.
5. **Respect Xuan-paper contrast & text-scale bounds**: Strip dark-background `Outline`/`Shadow` on Xuan-paper prose, normalize vanilla yellow/cyan rich-text tags, and verify zero clipping at `超大 (1.28x)`.
6. **Keep every UI enhancement config-gated and 32-bit RAM safe**: Guard large textures with bounded LRU eviction and allow disabling via `BepInEx/config/com.jyx.remaster.cfg`.

### 8.4 Comprehensive Release Audit Summary (`v0.9.13` → `v0.9.21`)
- **Build & Test Health**: `0 Warning / 0 Error`, **`53 / 53` unit tests PASS**, single clean `JyxRemasterMod.dll` (`394 KB`, zero duplicate legacy DLLs).
- **Harmony Parameter Parity**: Audited all patch classes after `v0.9.14` fix (`SaveAndGlobalDataPatches::MapUI.LoadMap` `mapName` & `StabilityAndBugFixPatches::AttackLogic.GetAttackResult` `sourceSprite`/`targetSprite`) -> **zero mismatches**.
- **Progression & Content Architecture**:
  - **Achievements (`118` total)**: 106 vanilla (4 Tianguan fixed in `v0.9.13`) + 3 MOD (`武道大会` / `鹿鼎记`) + 9 newly registered hidden titles (`v0.9.15`), filterable clickable list with unlock hints (`v0.9.16`), Tier 100 heirloom `百战侠名佩` (R3+ gated `+50%` team EXP & companion catch-up + Mythic `神` badge).
  - **Endgame Scaling**: Difficulty-scaled Yuanbao drops (`v0.9.13`), R11+ Zhenlong `hard 8–10` internal Canzhang drops & `八荒六合` manual-only event (`v0.9.17`), guest heroes `宇文逸` / `东方未明` + `葵花参悟` 3-battle gauntlet (`v0.9.18`), **R11+ Lv30 / R21+ Lv35 / R31+ Lv40 breakthrough synced for BOTH player and enemies** (`v0.9.19`), **R11+ 6-slot equipment affixes & Impeccable woodblock seal rarity UI** (`v0.9.20`), and **World A `武学精通` card polish** (`v0.9.21`).
- **Remaining Optional Future Work (before/after `v1.0.0`)**:
  - Ore-forging (`+6 → +8`) endgame crafting if desired later.
  - Missing vanilla `quantao.png` / `Wjinggangquantao.png` icons (not present in `resources.assets` `Texture2D`) if desired.
  - `Lv12` true manuals (`纯阳无极功真本` / `八荒六合唯我独尊功真本`) if desired.
  - Safe deletion of `game/Mod/wave6_inputs/` after user confirmation.
