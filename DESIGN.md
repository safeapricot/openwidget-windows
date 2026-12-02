# Design System Inspired by OpenWidget

> **Warm Obsidian Frosted Glass** — A lightweight, desktop-native telemetry, peripheral battery, and companion HUD aesthetic built for Windows 10 & 11 (`C# / WPF`, single-file `~485 KB` `.exe`, `0.0%` idle CPU, Per-Monitor DPI crispness, `EN / TR`).

| Attribute | Value |
| :--- | :--- |
| **Visual Identity** | Warm Obsidian Frosted Glass (`88%` default surface opacity, `30%–100%` tunable) |
| **Core Surfaces** | `#161311` (Obsidian Top) → `#1C1815` (Obsidian Bottom) → `#221D1A` (Glass Card) → `#2A231F` (Sub-Box) |
| **Default Accent** | `#E2925C` (Warm Apricot — adaptive tint engine, user-customizable via 2D spectrum) |
| **Primary Ink** | `#FAF6F2` (Warm Cream) / `#C7B9AE` (Sand Muted) / `#9E8E82` (Stone Subtle) |
| **Typography** | `Segoe UI` (system-native clear rendering, tabular telemetry alignment) |
| **Corner Language** | Nested rounded shells (`16px` window → `12px` card → `8px` metric well → `2px` bar/cell) |

---

## 1. Visual Theme & Atmosphere

OpenWidget avoids sterile `#000000` AMOLED voids and cold blue-slate developer dashboards in favor of **Warm Obsidian Glass**: espresso-tinted dark brown-charcoal surfaces (`#161311`–`#2A231F`) layered over the user's desktop wallpaper with controlled translucency (`88%` base alpha by default).

- **Adaptive Accent Tinting:** Rather than keeping chrome flat grey when the user changes their accent color, OpenWidget blends the active accent directly into every surface gradient (`8%–12%`), glass card (`10%`), sub-box (`12%`), and 1px hairline border (`28%–45%`). The entire HUD shifts mood cohesively—from cozy campfire amber (`#E2925C`) to deep forest emerald (`#10B981`) or midnight crimson (`#F43F5E`)—without ever becoming neon or washing out text contrast.
- **High-Density Desktop HUD:** Every pixel earns its keep. Cards sit tightly stacked inside a borderless, `Win + D` (Show Desktop)-immune sidebar (`370 × 620` default) flanked by compact companion windows (`Activity` and `Calendar`) that share the exact same glass physics.
- **Quiet Semantics:** The user accent owns interactive highlights, sparklines, and utilization bars, while critical hardware/system states (charging green, `≤ 10%` low battery red, muted mic coral, available update emerald) stay locked to unmistakable semantic colors.

---

## 2. Color Palette & Roles

### Palette Ratio

Approximate visual weight across the active desktop HUD:

```text
[██████████████████████████████████  ~68%  Warm Obsidian Surfaces & Translucent Cards (#161311 – #2A231F) ]
[████████  ~16%  Warm Cream & Sand Typography (#FAF6F2, #E6DDD6, #C7B9AE) ]
[████  ~9%   Accent-Tinted Umber Hairline Borders & Dividers (#38302A – #4A3E37) ]
[███  ~7%   Active Accent (#E2925C) & Locked Semantic Signals (#22C55E, #EF4444, #34D399) ]
```

### Dynamic Accent-Tinted Surface Formula (`ApplyTheme`)

OpenWidget computes translucent surfaces dynamically from the user's chosen `accent` color (`#E2925C` default) and `bgOpacityPercent` (`88` default, clamped `30`–`100`):

- `mainAlpha = round((bgOpacityPercent / 100) * 255)` (`~224` at `88%`)
- `cardAlpha = round((min(100, bgOpacityPercent * 0.65) / 100) * 255)` (`~146` at `88%`)
- `subAlpha = round((min(100, bgOpacityPercent * 0.55) / 100) * 255)` (`~123` at `88%`)
- Blending rule: `BlendColors(baseColor, accent, tintRatio, alpha)` linear RGB interpolation.

| Surface Role | Base RGB / Hex | Accent Tint Ratio | Alpha | Purpose |
| :--- | :--- | :--- | :--- | :--- |
| **Window Gradient Top** | `#161311` (`22, 19, 17`) | `8%` (`0.08`) | `mainAlpha` | Top stop of the outer HUD linear gradient |
| **Window Gradient Bottom** | `#1C1815` (`28, 24, 21`) | `12%` (`0.12`) | `mainAlpha` | Subtle warm deepening toward bottom of HUD |
| **Outer Window Border** | `#38302A` (`56, 48, 42`) | `35%` (`0.35`) | `220 / 255` | 1px outer frame separating HUD from wallpaper |
| **Glass Card Surface** | `#221D1A` (`34, 29, 26`) | `10%` (`0.10`) | `cardAlpha` | Primary module containers (`Weather`, `Telemetry`, etc.) |
| **Glass Card Border** | `#403630` (`64, 54, 48`) | `28%` (`0.28`) | `190 / 255` | Subtle frosted edge on cards |
| **Sub-Box / Metric Well** | `#2A231F` (`42, 35, 31`) | `12%` (`0.12`) | `subAlpha` | Nested metric pills (`Humidity`, `Wind`, `Rain`), `20×20` mini icon badges |
| **Sub-Box Border** | `#4A3E37` (`74, 62, 55`) | `30%` (`0.30`) | `180 / 255` | Inner container definition |
| **Weather Icon Well** | `#26201C` (`38, 32, 28`) | `22%` (`0.22`) | `210 / 255` | `38×38` top-right weather glyph badge (border `45%` tint @ `220`) |
| **Floating Toast Pill** | `#1E1A18` (`30, 26, 24`) | `75%` (`0.75`) | `240 / 255` | High-prominence transient feedback banner |

### Static Surfaces, Borders & Warm Cream Text Scale

| Token Role | Hex | Usage |
| :--- | :--- | :--- |
| **Primary Ink** | `#FAF6F2` | Hero weather temp, card titles, primary metric values, slider thumb stroke |
| **Header / Bright Text** | `#F5EFEA` | Top clock & uptime readout (`04:36 · 26 Nov Thu Up: 1h 17m`) |
| **Secondary Ink** | `#E6DDD6` / `#D7CBC2` | Dialog body copy, checklist labels, active descriptions |
| **Muted Metadata** | `#C7B9AE` / `#B8A99E` | Icon glyphs (`⚙`, `📌`), section subtitles, `Humidity / Wind / Rain` labels |
| **Subtle / Tertiary Ink** | `#9E8E82` / `#8E7F74` | Hardware sub-labels (`58°C · Ryzen 5 7500F`), calendar adjacent-month days |
| **Solid Modal Canvas** | `#1D1815` | Setup Wizard, Settings, & Confirmation dialogs (higher legibility over busy apps) |
| **Control Fill / Track** | `#26201D` / `#2A211C` | Header icon buttons (`btnMicHeader`, `btnLockDrag`, `btnSettingsHeader`), slider/bar tracks |
| **Elevated Control / Hover** | `#2E2520` / `#38281E` | Interactive button hovers, active option chips |
| **Static Hairline Dividers** | `#3D322C` / `#362C26` | Weather card internal divider, Settings modal section rules |

### Brand Accent & Curated Presets

- **Signature Default Accent:** `#E2925C` (**Warm Apricot** — drives active slider fill, telemetry percentages, telemetry sparklines, utilization bars, city location label, and primary calendar event dots).
- **Setup Wizard & Settings Swatches:**
  - `#E2925C` Warm Apricot *(Default)*
  - `#D97706` Amber Gold
  - `#C08457` Terracotta Clay
  - `#E07A5F` Sunset Coral
  - `#10B981` Emerald Mint
  - `#38BDF8` Sky Cyan
  - `#A78BFA` Soft Violet
  - `#F43F5E` Rose Crimson
- **Full 2D HSV Spectrum Picker:** Custom `360°` hue bar + Saturation/Value square lets users dial in any hex accent while preserving warm-obsidian surface harmony.

### Semantic & Functional Colors (Locked — Never Overridden by Accent)

| Signal | Hex | Component / Condition |
| :--- | :--- | :--- |
| **Battery Charging / Healthy** | `#22C55E` | Wireless device bar & `%` while charging (`⚡ Charging`), taskbar overlay |
| **Battery Critical Low (`≤ 10%`)** | `#EF4444` | Low-battery warning bar, percentage text & taskbar badge alert |
| **Update Available Pill** | BG `#163326` · Border `#34D399` · Icon `#6EE7B7` | Conditional `↻` header button left of Mic icon (download `%` progress & one-click restart) |
| **Success / Feedback** | `#34D399` / `#10B981` | Setup status checks, positive action confirmations, custom calendar event default |
| **Mic Muted / Error State** | `#FB7185` / `#F43F5E` | Header mic glyph when muted (`#FB7185`), tray icon mute slash (`#F43F5E`) |
| **Activity Mode — Study** | `#2EA043` | Pomodoro ring, `Studied Today` top split stripe, heatmap Study band |
| **Activity Mode — Work** | `#1D4ED8` | Work mode radial ring & toggle pill, heatmap Work split band |
| **Activity Mode — Gaming** | `#A78BFA` | Automatic game tracker ring, `Played Today` card, heatmap Gaming band |
| **Calendar Event Dots** | `#C084FC` / `#9A9CFF` / `Accent` | Exam (`#C084FC`), Secondary feed (`#9A9CFF`), Primary event (`Active Accent`) |

---

## 3. Typography Rules

OpenWidget ships with **zero bundled font files**, relying strictly on Windows' native **`Segoe UI`** stack with ClearType rendering for crisp fractional sizing at both `100%` and `125%–200%` Per-Monitor DPI scaling.

- **Web / Cross-Platform Stack:** `'Segoe UI', -apple-system, BlinkMacSystemFont, system-ui, sans-serif`

### Type Hierarchy

| Role | Size (`px`) | Weight | Color Token | Where Used |
| :--- | :--- | :--- | :--- | :--- |
| **Hero Temperature** | `30` | Bold | `#FAF6F2` | Main weather readout (`41°`) |
| **Calendar Day Number** | `27` | Bold | `#FAF6F2` | Active numeric day in Calendar widget (`26`) |
| **Timer Readout** | `19` – `23` | Bold | `#FAF6F2` | Activity radial countdown / stopwatch (`25 min`) |
| **Modal / Wizard Title** | `16.5` – `18.5` | Bold | `#FAF6F2` | Settings & Setup Wizard headings |
| **Section / Card Title** | `12` – `13` | SemiBold | `#FAF6F2` | `Weather`, `Monitor Brightness`, `Wireless Devices`, `Telemetry`, `Clipboard History` |
| **Primary UI Baseline** | `11.5` | Regular / SemiBold | `#F5EFEA` / `#FAF6F2` | Top bar clock & uptime, hardware row labels, brightness names, header icons |
| **Telemetry / Metric Detail** | `10.5` – `11` | Regular / SemiBold | `#B8A99E` / `#C7B9AE` | Inline hardware specs (`58°C · Ryzen 5 7500F`), preset chips (`15%`, `40%`), poll rate (`1000 Hz · ⚡ Charging`) |
| **Accent Readout Value** | `11.5` | SemiBold / Bold | `Active Accent` | Right-aligned monitor brightness `%`, CPU/RAM/GPU/VRAM `%`, ping `9 ms`, location link (`New York`) |
| **Micro Badges & Labels** | `9.5` – `10` | SemiBold | Semantic / `#9E8E82` | Network quality pill (`Great` / `Good` / `Fair`), heatmap month headers (`Apr`–`Nov`), clipboard timestamp (`04:35`) |

### Formatting Conventions

- **Middle-Dot Grouping:** Dense inline metadata uses ` · ` (`U+00B7`) or ` • ` (`U+2022`) instead of vertical multi-line stacking (e.g. `04:36 · 26 Nov Thu Up: 1h 17m`, `58°C · Ryzen 5 7500F`, `1000 Hz • ⚡ Charging`).
- **Right-Anchored Numeric Column:** Utilization percentages (`7%`, `36%`, `58% Used`) and battery percentages (`75%`, `81%`) align cleanly on the trailing right edge so scanning down the sidebar never causes eye zig-zagging.

---

## 4. Component Stylings & Corner Radius Scale

### Border Radius Scale

OpenWidget uses **concentric nested rounding**—larger outer containers step down cleanly as you move inward:

| Scale Tier | Radius (`px`) | Components |
| :--- | :--- | :--- |
| **Micro** | `2px` | `4px`-tall progress bar tracks & fills, slider track, yearly heatmap day squares |
| **Mini** | `4px` – `5px` | `20×20` telemetry row icon badges (`5px`), status/ping chips (`4px`), custom `5px` scrollbars |
| **Control** | `6px` – `8px` | Top header icon buttons (`↻`, `🎙`, `📌`, `⚙`), preset chips (`15%`–`100%`), mode pills (`Default`, `Gaming`, `Work`), Weather sub-metric wells (`8px`) |
| **Inner Well** | `10px` – `11px` | Weather icon badge (`38×38`, `10px`), Companion stat cards, Dialog inputs & secondary cards (`10px`–`11px`) |
| **Glass Card** | `12px` | Main collapsible module cards (`CreateGlassCard`) & floating Toast notifications |
| **Window Shell** | `15px` – `16px` | Main HUD, Activity Widget, Calendar Widget outer `Border` (`16px`), Setup/Settings modal shells (`15px`–`16px`) |
| **Full Circle** | `50%` (`Radius = Height / 2`) | Activity radial timer ring (`54px`), `14×14` slider thumb (`7px`), `30×30` theme preset swatches (`15px`), active calendar day marker |

### Core Component Anatomy

1. **Header Utility Bar (`headerGrid`)**
   - **Left (`1*`):** Single-line Clock · Date · Uptime (`#F5EFEA`, `11.5px` SemiBold, ellipsis-trimmed).
   - **Right (`Auto × 4`):** Conditional **Update Button** (`btnUpdateHeader` — `Visibility.Collapsed` until newer GitHub release detected; `#163326` fill, `1px` `#34D399` border, `#6EE7B7` `↻` glyph that switches to live `%` download indicator), **Mic Mute Toggle** (`#26201D`, turns `#FB7185` when muted), **Lock/Drag Pin** (`📌`), and **Settings Gear** (`⚙`).
   - Button padding is tight (`6–7px` horizontal, `3px` vertical) with `2–4px` inter-button gaps.

2. **Collapsible & Reorderable Frosted Glass Cards (`CreateGlassCard`)**
   - Preceded by a slim section header row (`Section Icon + Title` left; optional pill toggle like `Linked / Separate`, `↻` refresh, and `⌄` collapse chevron right).
   - Card itself: `CornerRadius(12)`, `BorderThickness(1)`, `Padding(12, 10, 12, 10)`, dynamic `cardBgCol` fill + `cardBorderCol` stroke.
   - Supports drag-and-drop section reordering directly from section headers.

3. **Modern Accent Slider (`CreateModernSlider`)**
   - `18px` hit target height centered over a `4px`-tall `#2A211C` track (`CornerRadius(2)`).
   - Fill bar adopts `Active Accent`; circular thumb is `14×14` filled with `Active Accent` and framed by a crisp `2px` `#FAF6F2` (Warm Cream) ring.
   - Supports click-to-jump (`IsMoveToPointEnabled`) and mouse-wheel `±5%` stepping for monitor brightness.

4. **Telemetry Row**
   - Horizontal grid row combining: `[20×20 Sub-Box Icon (r=5px)]` + `[Label]` + `[Inline Hardware/Usage Spec]` + `[Compact Accent Polyline Sparkline (CPU/GPU)]` + `[4px Progress Bar]` + `[Right-Aligned Accent %]`.
   - Zero card-per-row bloat: all telemetry rows live cleanly inside one unified `Telemetry` glass card.

5. **Activity Radial Ring & Stacked Yearly Heatmap**
   - Circular segmented/ring countdown indicator (`25 min`, mode badge beneath, circular play button & reset glyph beside it).
   - Bottom 52-week heatmap renders `2px`-rounded daily cells segmented into proportional bands (`Study` `#2EA043`, `Work` `#1D4ED8`, `Gaming` `#A78BFA`) layered over `8h` PC-uptime background tint.

6. **Taskbar Wireless Battery Overlay**
   - Ultra-compact floating pill docked cleanly over the Windows taskbar: mini device glyph + compact percentage badge (`#22C55E` charging, `#EF4444` `≤ 10%`, neutral `#FAF6F2` normal), auto-hidden behind fullscreen apps/games.

---

## 5. Layout Principles & Window Geometries

### Window Footprint Defaults

| Surface | Default Size (`W × H`) | Constraints / Notes |
| :--- | :--- | :--- |
| **Main HUD Sidebar** | `370 × 620` | `MinWidth: 335`, `MinHeight: 380`; outer scroll padding `14px, 12px, 14px, 14px` |
| **Activity Companion** | `540 × 310` | 2-column top (`Radial Timer` left, `Studied / Played / PC Uptime` right) + full-width yearly heatmap bottom |
| **Calendar Companion** | `468 × 258` | 2-column split: fixed compact monthly calendar grid left + scrollable daily agenda right |
| **Settings & Setup Wizard** | `480` width (auto height) | Solid `#1D1815` modal with `22px, 16px, 22px, 18px` padding and `1px` `#362C26` dividers |

### Spatial Rhythm

- **Card Cadence:** `12px` top margin before subsequent section headers (`2px` on the first visible section), `6px` gap between header and its glass card.
- **Internal Card Padding:** `12px` horizontal, `10px` vertical (`12, 10, 12, 10`) on main cards; `6px` padding inside compact weather sub-metric wells; `4px` outer window margin to let the drop shadow breathe without clipping.
- **Auto-Hiding Sections:** Sections with zero active targets (e.g., `Wireless Devices` when all peripherals are off, or `Monitors` when `showSecMonitors` is off) collapse cleanly (`Visibility.Collapsed`) rather than showing empty placeholders.

---

## 6. Depth & Elevation

OpenWidget communicates hierarchy primarily through **translucent alpha stepping and tinted 1px borders**, reserving drop shadows strictly to separate floating windows from the desktop wallpaper:

- **Tier 0 — Desktop Wallpaper:** User's live Windows background.
- **Tier 1 — Outer Window Glass (`100%` of user opacity, `88%` default):** `DarkTop #161311 → DarkBottom #1C1815` gradient + `DropShadowEffect(Black, BlurRadius: 14, ShadowDepth: 2, Opacity: 0.60)`.
- **Tier 2 — Frosted Glass Card (`65%` of user opacity):** Slightly lighter `#221D1A` + `10%` accent tint, `1px` border (`#403630` + `28%` accent tint). No inner drop shadow.
- **Tier 3 — Nested Sub-Box / Pill (`55%` of user opacity):** `#2A231F` + `12%` accent tint, `1px` border (`#4A3E37` + `30%` accent tint) for metric wells and mini icon badges.
- **Tier 4 — Modal / Floating Toast (`94%–100%` opacity):** Deep solid `#1D1815` modals with `DropShadowEffect(BlurRadius: 16–18, Opacity: 0.68–0.70)` and high-accent `#1E1A18` toast pills (`75%` accent blend @ `240/255`).

---

## 7. Do's and Don'ts

### Do

- **Do** keep dark surfaces warm-espresso (`#161311`–`#2A231F`) and tint both fills (`8%–12%`) and 1px hairline borders (`28%–35%`) toward the active accent.
- **Do** use Warm Cream (`#FAF6F2` / `#C7B9AE`) instead of pure harsh `#FFFFFF` so dark glass cards read softly at night.
- **Do** isolate interactive/quantitative focus using the active accent (`#E2925C` default) strictly for sparklines, bar fills, slider thumbs, active icons, and right-aligned metric values.
- **Do** protect semantic status colors (`#22C55E` charging, `#EF4444` low battery, `#34D399`/`#6EE7B7` update pill, `#FB7185` muted mic) regardless of which custom accent color the user picks.
- **Do** format dense telemetry cleanly on single lines with `·` separators and right-aligned percentages.
- **Do** keep both `EN` and `TR` strings concise enough to survive a `335px` minimum sidebar width without wrapping or clipping.

### Don't

- **Don't** use cold grey/navy backgrounds (e.g., `#0F172A`, `#1E293B`) or stark `#000000` flat black boxes—they break the warm obsidian glass identity.
- **Don't** flood large card backgrounds with solid `100%` accent color; the accent belongs on controls, borders, progress fills, and key numbers.
- **Don't** add multi-card nesting beyond Tier 3 (`Outer → Card → Sub-Box`) or stack drop shadows onto inner cards.
- **Don't** force empty states in the main HUD for absent hardware (e.g., `"No wireless mouse connected"`); collapse unavailable hardware sections automatically.
- **Don't** introduce heavy external webfont bundles or oversized icon toolbars; preserve lightweight native clarity.
- **Don't** make modals translucent below `90%` when presenting dense checklists or inputs—switch up to `#1D1815` solid dark obsidian.

---

## 8. Responsive, Multi-Window & Platform Behavior

- **Borderless Lock / Unlock Chrome:** Uses WPF `WindowChrome` (`CaptionHeight = 0`). In **Locked Mode** (`📌`), `ResizeBorderThickness = 0` prevents accidental edge grabs on the desktop; unlocking sets `ResizeBorderThickness = 8` for smooth resizing down to `335 × 380`.
- **`Win + D` (Show Desktop) Immunity:** Desktop HUD windows stay anchored smoothly above the wallpaper rather than minimizing alongside normal application windows.
- **Per-Monitor DPI & Dual-Mode Clarity:** Native WPF vector typography, `Polyline` sparklines, and `CornerRadius` borders scale crisply across mixed-DPI displays.
- **Fullscreen Smart Hiding:** The Taskbar Wireless Battery Overlay detects active fullscreen applications/games and hides automatically without user intervention.
- **Adaptive Heatmap Reflow:** The Activity Widget's 52-week yearly grid recomputes square dimensions dynamically when resized (`lastHeatmapLayoutWidth / Height`), maintaining `2px` rounded geometry cleanly.
- **Bilingual UI Parity (`EN / TR`):** Every header tooltip, badge (`Great`/`Harika`), and date format (`04:36 · 26 Nov Thu` / `Açık: 2s 15dk`) switches live with zero layout overflow.

---

## 9. Agent Prompt Guide

### Quick CSS Design Tokens (`:root`) — For Web / Docs / Companion UIs

```css
:root {
  /* Core Warm Obsidian Surfaces (Default 88% Opacity + Warm Apricot #E2925C tint) */
  --ow-bg-top: rgba(38, 29, 23, 0.88);
  --ow-bg-bottom: rgba(51, 38, 29, 0.88);
  --ow-surface-modal: #1d1815;
  --ow-card-bg: rgba(53, 40, 32, 0.57);
  --ow-subbox-bg: rgba(64, 48, 38, 0.48);
  --ow-control-bg: #26201d;
  --ow-control-hover: #2e2520;

  /* Accent-Tinted Borders & Dividers */
  --ow-border-outer: rgba(115, 82, 59, 0.86);
  --ow-border-card: rgba(109, 79, 60, 0.75);
  --ow-border-subbox: rgba(119, 87, 66, 0.71);
  --ow-divider: #362c26;

  /* Typography (Warm Cream Scale) */
  --ow-font: 'Segoe UI', -apple-system, BlinkMacSystemFont, system-ui, sans-serif;
  --ow-text-primary: #faf6f2;
  --ow-text-header: #f5efea;
  --ow-text-secondary: #e6ddd6;
  --ow-text-muted: #c7b9ae;
  --ow-text-subtle: #9e8e82;

  /* Active Brand Accent & Semantic Statuses */
  --ow-accent: #e2925c;
  --ow-status-charging: #22c55e;
  --ow-status-critical: #ef4444;
  --ow-status-update-bg: #163326;
  --ow-status-update-border: #34d399;
  --ow-status-update-fg: #6ee7b7;
  --ow-status-muted: #fb7185;

  /* Radii */
  --ow-radius-shell: 16px;
  --ow-radius-card: 12px;
  --ow-radius-subbox: 8px;
  --ow-radius-control: 6px;
  --ow-radius-bar: 2px;
}
```

### Native WPF / C# 5.0 Token Helper (`OpenWidget.cs` Style)

```csharp
// Warm Obsidian Frosted Glass surface blender (C# 5.0 compatible)
Color darkTop    = BlendColors(Color.FromRgb(22, 19, 17), accent, 0.08, mainAlpha);
Color darkBottom = BlendColors(Color.FromRgb(28, 24, 21), accent, 0.12, mainAlpha);
Color outerEdge  = BlendColors(Color.FromRgb(56, 48, 42), accent, 0.35, 220);

Color cardBg     = BlendColors(Color.FromRgb(34, 29, 26), accent, 0.10, cardAlpha);
Color cardEdge   = BlendColors(Color.FromRgb(64, 54, 48), accent, 0.28, 190);

Color subBoxBg   = BlendColors(Color.FromRgb(42, 35, 31), accent, 0.12, subAlpha);
Color subBoxEdge = BlendColors(Color.FromRgb(74, 62, 55), accent, 0.30, 180);
```

### Style Prompt for AI Coding Agents

> **Copy-paste prompt:**
> *"Follow OpenWidget's Warm Obsidian Frosted Glass `DESIGN.md`: build dark UI components on layered espresso-obsidian translucent surfaces (`#161311` → `#1C1815` outer shell with `16px` radius, `#221D1A` glass cards with `12px` radius, `#2A231F` metric sub-boxes with `8px` radius) subtly tinted (`8%–12%` fills, `28%–35%` 1px borders) by the primary Warm Apricot accent `#E2925C`. Render typography in `Segoe UI` using Warm Cream (`#FAF6F2`) for hero figures/titles, Sand Muted (`#C7B9AE` / `#9E8E82`) for metadata, and right-aligned `#E2925C` values for live percentages and sparklines. Keep information density crisp with single-line `·`-delimited hardware details, reserve `#22C55E` / `#EF4444` / `#34D399` / `#FB7185` strictly for semantic hardware/app states, and never flood large backgrounds with pure `#000000` or solid accent color."*
