# 🎨 BoxBox Brand

How BoxBox looks and sounds. The logo files live in [assets/brand](../../assets/brand), and every colour value lives in [colours.html](colours.html): open it in a browser to see each token in light and dark.

## 🗣️ Who BoxBox Is

**BoxBox is your race engineer for the F1 games.**

- 🎮 **Play.** It makes the game more fun and looks good doing it.
- 🎧 **Engineer.** It gives you the feeling of being on the pit wall: precise, technical, calm.
- 📈 **Improve.** It actually makes you faster: setup, practice, driving and strategy.

### Voice

A good race engineer on the radio: concise, clever, a bit of banter, always on your side. The voice sets the tone of alerts, empty states and error messages as much as the look does.

## 🏁 Logo

### Files

| File | Use |
|---|---|
| [mark.svg](../../assets/brand/mark.svg) | The mark on its own, for pages: the README and the site |
| [mark-small.svg](../../assets/brand/mark-small.svg) | The same design with heavier lines and wheels, for drawing the mark at 16 and 32 px |
| [wordmark.svg](../../assets/brand/wordmark.svg) | "BoxBox" with the race line, used everywhere, including the app's sidebar |
| [lockup.svg](../../assets/brand/lockup.svg) | The wordmark with the mark between the two calls, for the README header and the site |
| [icon.svg](../../assets/brand/icon.svg) | The app icon at 48 px and up: the mark on a square carbon tile, for the exe and installer icons |
| [icon-small.svg](../../assets/brand/icon-small.svg) | The app icon at 16 and 32 px, drawn from `mark-small.svg` with less padding: the favicon and small Windows icons |
| [icon-maskable.svg](../../assets/brand/icon-maskable.svg) | A full-bleed app icon on carbon, with the mark inside the 80% safe zone, for installing the dashboard to a tablet or phone home screen |

Other formats, such as `.ico` files and PNGs, are generated from these SVGs, never drawn separately. [Contributing](../../.github/CONTRIBUTING.md#icons) says how.

### What It Means

The mark is two slim italic boxes side by side, slanted at 12°, the angle of Saira's italic. The solid box is narrower than the outlined one, as wide as the outline's centre line, because a solid shape looks bigger than an outlined one of the same size. This way the two read as equal.

1. **At a glance:** two boxes, "box box".
2. **Explained:** a one-stop strategy. The first stint is drawn in outline, the second solid, and the gap between them is the pit stop.
3. **Look closer:** the gap is a car seen from above, in its pit box. Its wheels are blocks inside the outlined stint and cut-outs in the solid one, with the bigger rear wheels at the bottom. Its nose narrows at the top, and the short bar under it, about as wide as the rear wheels, is the rear wing.

### Wordmark and Lockup

The wordmark is "BoxBox" in Saira Bold Italic at 112% width, converted to outlines, with the spacing between x and B adjusted by hand. The first "Box" is in the text colour and the second in Ember. A race line runs under the name, with a pit tick exactly between the two calls. There is one version, used everywhere.

In the lockup, the mark sits between the two calls, with its boxes running from the wordmark's cap height to its baseline. The race line runs up to it from both sides and the car's rear wing completes it, so the whole name reads as a strategy chart with your car in the stop, with no pit tick needed. Use the lockup only at large sizes, such as the README header and the site; anywhere small, use the wordmark.

### How the Files Are Built

- All geometry is plain paths, with no fonts or embedded images. The SVGs are the source of truth: edit them directly.
- The mark, wordmark and lockup set fallback colours on their shapes, a mid grey and a mid Ember that read at 3:1 or better on white and on a dark taskbar, for icon converters that ignore CSS. A `prefers-color-scheme` media query then sharpens them to near-black or white plus Ember wherever CSS is supported.
- The icons have their own carbon background, so they use the dark colours only: white and Ember on carbon.

### Rules

- The logo always uses the brand colours and never follows the Team theme.
- App icons always use the carbon tile, so they look the same on any background. Only the logo on a page follows the page's light or dark theme.
- In the app, the wordmark is an inline component coloured by CSS variables, so it follows the app's own light or dark setting rather than the OS.
- A logo shown as an image, such as in the README on GitHub, follows the visitor's OS setting through its media query, not the site's theme.

## 🌈 Colour

[colours.html](colours.html) holds every token, its light and dark values, what each group is for and the colour rules. In short:

- **Brand:** Ember and cyan, the logo's own colours, which never change.
- **Themeable:** primary (Ember), secondary (cyan) and tertiary (chalk grey). Primary is your car and the main action, secondary the rival, links and focus, and tertiary the reference lap.
- **Fixed:** everything else, from the cool carbon neutrals to status, timing, flags, tyres and telemetry channels. Each racing meaning has its own token, even where two values match, so changing one never changes another.

Signal orange was tried as the accent and dropped as too harsh over large areas. Violet is avoided because it clashes with fastest-sector purple.

## 🎨 Themes

There are two themes in settings, and no custom colour picker:

- **BoxBox**, the default: Ember, cyan and chalk.
- **Team:** when a session starts, primary and secondary come from the player's car's livery colours in the Participants packet (`m_liveryColours`), which covers My Team and custom liveries. If the car has no usable livery colour, the theme stays BoxBox.

Livery colours can be anything, including black, white or neon, so they are adjusted in OKLCH before use: lightness and saturation are clamped per mode, a readable text colour is worked out, and shades are generated, all with CSS relative colour syntax. A near-neutral livery colour, such as black, white or silver, is skipped for the next one. Only primary, secondary and tertiary ever change.

## 🔤 Type

- **Display and wordmark:** Saira, italic and semi-expanded.
- **UI text:** Inter.
- **Numbers:** JetBrains Mono with tabular figures, so lap times don't shift sideways as they change.

All three are under the SIL Open Font License. They are bundled with the app through Fontsource, never loaded from a font CDN, because the app runs locally and may be offline.

## 🧩 Style

- Square corners (the shadcn Lyra style), hairline borders, small uppercase labels with letter spacing, and slanted parallelogram tabs and badges.
- Kerb stripes only for warnings and loading. No glows or gradients.
- The polish of Linear or Vercel, the content of MoTeC and the readability of F1 TV graphics, but never the dense grey wall of real telemetry software.
- Depth follows the mode: Driving shows one notification at a time, large enough to read in a glance, Pit wall is the engineer's view, and Factory is for digging in. Each panel gives the answer first and the detail on tap.
- Driving mode uses the same theme, less dense and with larger components, not a separate high-contrast look.
