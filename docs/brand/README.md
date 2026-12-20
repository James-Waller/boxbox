# 🎨 BoxBox Brand

How BoxBox looks and sounds. The logo files live in [assets/brand](../../assets/brand), every colour value lives in [tokens.css](../../web/src/tokens.css), and [colours.html](colours.html) shows each token in light and dark: open it in a browser from a checkout.

## 🗣️ Who BoxBox Is

**BoxBox is your race engineer for the F1 games.**

- 🎮 **Play.** It makes the game more fun and looks good doing it.
- 🎧 **Engineer.** It gives you the feeling of being on the pit wall: precise, technical, calm.
- 📈 **Improve.** It actually makes you faster: setup, practice, driving and strategy.

### Voice

A good race engineer on the radio: concise, clever, a bit of banter, always on your side. The voice sets the tone of notifications, empty states and error messages as much as the look does.

## 🏁 Logo

### Files

| File | Use |
|---|---|
| [lockup.svg](../../assets/brand/lockup.svg) | The logo: the mark, then "BoxBox" as one word, used in the app's sidebar, the README and the site |
| [mark.svg](../../assets/brand/mark.svg) | The mark on its own, with no background, for anywhere the mark appears without the name |
| [icon.svg](../../assets/brand/icon.svg) | The app icon at 48 px and up: the mark on a square carbon tile, for the exe and installer icons |
| [icon-small.svg](../../assets/brand/icon-small.svg) | The app icon at 16 and 32 px: the mark with bigger wheel cut-outs, a thicker, wider wing and less padding, so it still reads when tiny. For the favicon and small Windows icons |
| [icon-maskable.svg](../../assets/brand/icon-maskable.svg) | A full-bleed app icon on carbon, with the mark inside the 80% safe zone, for installing the dashboard to a tablet or phone home screen |

Other formats, such as `.ico` files and PNGs, are generated from these SVGs, never drawn separately. [Contributing](../../.github/CONTRIBUTING.md#icons) says how.

### What It Means

The mark is two solid italic B's facing each other, slanted at 12°, the angle of Saira's italic. The first is in the text colour and the second in Ember, like the two calls in the name. Their strokes are even: each B's outer stem is as thick as the side next to its cut-outs.

1. **At a glance:** BB, for BoxBox.
2. **Look closer:** the gap between the two B's is a car seen from above, in its pit box. Where the B's meet in the middle, the gap widens like the sidepods, and the bowls narrow it towards the nose and the rear, like the car's coke-bottle shape. The cut-outs in each B are its wheels, with the bigger rear wheels at the bottom, and the short bar under it is the rear wing.

### Lockup

The lockup is the one logo: the mark, then the name. It spells "BoxBox" as one word in Saira Bold Italic at 112% width, converted to outlines. The first "Box" is in the text colour and the second in Ember. The mark sits to the left of the name, with its B's running from the cap height to the baseline, so they never read as extra letters. A race line underlines the name, and the car's rear wing sits under the mark, level with it.

When the app's sidebar collapses, its edge cuts the name off from the right until only the mark is left, and expanding it brings the name back. The mark stays still throughout, in line with the mode icons. With reduced motion on, it changes straight away. On phones the sidebar never collapses, so it always shows the whole lockup.

### How the Files Are Built

- All geometry is plain paths, with no fonts or embedded images. The SVGs are the source of truth: edit them directly.
- The mark and lockup set fallback colours on their shapes, a mid grey and a mid Ember that read at 3:1 or better on white and on a dark taskbar, for icon converters that ignore CSS. A `prefers-color-scheme` media query then sharpens them to near-black or white plus Ember wherever CSS is supported.
- The icons have their own carbon background, so they use the dark colours only: white and Ember on carbon.
- The car's gap and the wheel cut-outs are drawn a little wider than they need to be on white. Light shapes on a dark background look bolder, which would otherwise close them up, so the shapes are tuned for dark.
- The sidebar's collapse is drawn by clipping the lockup, with values in the app's [index.css](../../web/src/index.css) that depend on the shape of `lockup.svg` and the sidebar's widths. The cut leans at the italic angle and stays just inside the sidebar's edge as it moves. The sidebar header's left padding centres the mark over the mode icons. If the lockup is redrawn, work both out again so the collapsed sidebar still shows exactly the mark.

### Rules

- The logo always uses the brand colours and never follows the Team theme.
- App icons always use the carbon tile, so they look the same on any background. Only the logo on a page follows the page's light or dark theme.
- In the app, the lockup is an inline component coloured by CSS variables, so it follows the app's own light or dark setting rather than the OS.
- A logo shown as an image, such as in the README on GitHub, follows the visitor's OS setting through its media query, not the site's theme.

## 🌈 Colour

[colours.html](colours.html) shows every token from [tokens.css](../../web/src/tokens.css), its light and dark values, what each group is for and the colour rules. In short:

- **Brand:** Ember, the logo's own colour, which never changes.
- **Themeable:** primary (Ember), the main button and the selected mode. It's the only colour the Team theme changes.
- **Fixed:** everything else, from the cool carbon neutrals and the grey secondary buttons to status, timing, flags, tyres and telemetry channels. Each racing meaning has its own token, even where two values match, so changing one never changes another.

Brand colour appears only in the logo, the selected mode and the main button. Cyan is only for focus and links, the same in both themes. The selected mode has Ember text, a light Ember tint and a bar on its left edge.

Signal orange was tried as the accent and dropped as too harsh over large areas. Violet is avoided because it clashes with fastest-sector purple.

### Your Car

Your car stands out by weight and size, not colour, and every car keeps its livery colour:

- **Running order:** your row is bold, a little taller and shaded, with a bar on its left edge.
- **Charts:** your line is the thickest and labelled. A teammate's line is dashed, as teammates share a livery.
- **Map:** your dot is the biggest, outlined and labelled.

In comparisons, a rival has its own livery colour and a reference lap is a dashed grey line.

## 🎨 Themes

There are two themes in settings, and no custom colour picker:

- **BoxBox**, the default: Ember.
- **Team:** when a session starts, primary comes from the player's car's livery colours in the Participants packet (`m_liveryColours`), which covers My Team and custom liveries. If the car has no usable livery colour, the theme stays BoxBox.

Livery colours can be anything, including black, white or neon, so they are adjusted in OKLCH before use to stay readable in light and dark: lightness and saturation are clamped per mode, a readable text colour is worked out, and shades are generated. This happens in TypeScript rather than CSS relative colour syntax, which older tablets don't support. A near-neutral livery colour, such as black, white or silver, is skipped for the next one. Only primary ever changes.

## 🔤 Type

- **Headings:** Saira, in italic at 112% width, like the logo.
- **Text:** Inter.
- **Numbers:** JetBrains Mono with tabular figures, so lap times don't shift sideways as they change. It's used only for numbers.

All three are under the SIL Open Font License. They are bundled with the app through Fontsource, never loaded from a font CDN, because the app runs locally and may be offline.

## 🧩 Style

- Square corners (the shadcn Lyra style), hairline borders, small uppercase labels with letter spacing, and slanted parallelogram tabs and badges.
- Kerb stripes only for warnings and loading. No glows or gradients.
- The polish of Linear or Vercel, the content of MoTeC and the readability of F1 TV graphics, but never the dense grey wall of real telemetry software.
- Each panel gives the answer first and the detail on tap.
- Every element earns its space: no headings or labels the context already gives, status stays quiet until something's wrong, and numbers sit in fixed-width columns so nothing moves as they change.
- Driving mode uses the same theme, less dense and with larger components, not a separate high-contrast look.
