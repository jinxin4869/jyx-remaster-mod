# Design System — World A: 宋版書閣 · 宣紙墨韻 (Song-Edition Woodblock & Xuan-Paper Remaster)

<!-- impeccable:design-schema 1 -->

## 1. Visual World & Thesis
- **Committed World**: Song-dynasty woodblock martial manuals (`宋刻本`) paired with Song Gongbi (工笔) ink-celadon artwork.
- **Role in Gameplay**: Operates as a calm, high-contrast PC RPG interface that elevates the 2015 mobile Unity UI without erasing *Jin Yong Qunxia Zhuan X*'s classical wuxia identity.
- **Anti-Goals**: No modern gacha gloss, no sci-fi neon glow, no crowded 3-column walls of widgets, no clashing stock clipart (e.g., yellow envelopes or blue floppy icons).

## 2. Color Palette (World A Tokens)

| Role | Hex | RGBA (Unity `Color`) | Usage |
|---|---|---|---|
| **Xuan Paper Ground** | `#E6DAC0` | `(0.902, 0.855, 0.753, 0.94)` | Primary panel & reading surface |
| **Xuan Paper Sub-Ground** | `#DCCEB2` | `(0.863, 0.808, 0.698, 0.93)` | Secondary strips, footer strips inside panels |
| **Dark Ink Scrim** | `#1A140F` | `(0.102, 0.078, 0.059, 0.45)` | Full-screen backdrop wash over bright scenes |
| **Header / Chrome Ink** | `#221C16` | `(0.133, 0.110, 0.086, 0.92)` | Top/bottom bars, `返回游戏`, dark pills |
| **Primary Ink Text** | `#261E16` | `(0.149, 0.118, 0.086, 1.00)` | Body text & labels on Xuan paper (Contrast > 11:1) |
| **Secondary Ink Text** | `#5E4E3C` | `(0.369, 0.306, 0.235, 1.00)` | Captions, dividers, muted values on Xuan paper |
| **Ivory Text (on Dark)** | `#F6EEDA` | `(0.965, 0.933, 0.855, 1.00)` | Text on dark ink, walnut, celadon, or cinnabar buttons |
| **Cinnabar Seal Accent** | `#9E3A2D` | `(0.620, 0.227, 0.176, 0.96)` | Section titles, active pills, primary CTA (`存档`), corner seals |
| **Antique Bronze Outer** | `#58422A` | `(0.345, 0.259, 0.165, 0.95)` | Outer frame border on Xuan paper |
| **Antique Gold Inner** | `#B89254` | `(0.722, 0.573, 0.329, 0.88)` | Inner hairline rule, slider active fill, button borders |
| **Celadon Action Fill** | `#3A564C` | `(0.227, 0.337, 0.298, 0.95)` | Secondary action CTA (`读档`, positive confirm) |
| **Walnut Neutral Fill** | `#443628` | `(0.267, 0.212, 0.157, 0.95)` | Neutral action CTA (`主菜单`, inactive toggle box) |

## 3. Typography & Global Text Scale
- **Font Family**: Inherit the game's bundled Simplified Chinese UI font from existing scene `Text` components (zero external font shipping).
- **Text Scale Modes** (persisted in `PlayerPrefs` and configurable live in `SystemPanelUI`):
  - `标准 (0)`: `1.00x` (vanilla baseline)
  - `较大 (1)`: `1.15x` (recommended default for 1080p–1440p PC monitors)
  - `超大 (2)`: `1.28x` (maximum legibility, clamped safely at `[12, 48]`)
- **Contrast Discipline**: On Xuan paper (`#E6DAC0`), remove heavy black `Outline`/`Shadow` artifacts from vanilla white-on-scenery labels so dark ink text (`#261E16`) renders crisply without muddy halos.

## 4. Frame & Component Grammar
- **Double Key-Fret Frame**: Outer `2px` antique-bronze border (`#58422A`), inset `5px` inner `1px` antique-gold hairline (`#B89254`), and `14px` cinnabar L-corner brackets (`#9E3A2D`).
- **Layout Rhythm**: Maximum 2 balanced columns per modal panel, `52px` vertical row rhythm for interactive settings, generous margins above headings and between panel and bottom action bar.
- **Segmented Pills**: Compact equal-width buttons (`#9E3A2D` active + ivory text; `#342A22` inactive + warm parchment text) for discrete choices (`文字大小`, `战斗倍速`, `周回经验`, `箱子排序`, `奥义优先`).
- **Sliders**: Dark walnut track (`#362B21`) with antique-gold border, warm amber-gold fill (`#A86C2A`), ivory knob (`#F6EEDA`), and dark-ink percentage readout.

## 5. Rollout Roadmap (5 Target Surfaces)
1. **v0.5.0 (Current)**: `SystemPanelUI` (World A Options + MOD Settings + Live Global Text Scale `标准 / 较大 / 超大`).
2. **Phase 2**: `ShopUI` / `ItemMenu` (Squirrel Inn Chest, Inventory, Shop unified World A styling + sort switcher + batch deposit).
3. **Phase 3**: `RolePanelUI` / `ItemSkillDetailPanelUI` (Character sheet + `+5`/`+10` stat allocation + Aoyi readability).
4. **Phase 4**: `BattleField` / `BattleConfigUI` (Speed step cycling + buff/debuff duration summary).
5. **Phase 5**: `MapUI` (World map header polish + toggleable active quest tracker).
