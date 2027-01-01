import type { RgbColour } from "@/lib/live-message"

export interface TeamColour {
  light: string
  dark: string
}

interface Oklch {
  lightness: number
  chroma: number
  hue: number
}

interface LightnessRange {
  lowest: number
  highest: number
}

const neutralChroma = 0.04
const highestChroma = 0.2
const lightThemeLightness: LightnessRange = { lowest: 0.45, highest: 0.66 }
const darkThemeLightness: LightnessRange = { lowest: 0.64, highest: 0.86 }
const noTeamColour: TeamColour = {
  light: "var(--muted-foreground)",
  dark: "var(--muted-foreground)",
}

function toLinear(channel: number): number {
  const value = channel / 255

  return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4
}

function toOklch({ red, green, blue }: RgbColour): Oklch {
  const r = toLinear(red)
  const g = toLinear(green)
  const b = toLinear(blue)
  const l = Math.cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b)
  const m = Math.cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b)
  const s = Math.cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b)
  const a = 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s
  const bAxis = 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s

  return {
    lightness: 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s,
    chroma: Math.hypot(a, bAxis),
    hue: ((Math.atan2(bAxis, a) * 180) / Math.PI + 360) % 360,
  }
}

function clamp(value: number, lowest: number, highest: number): number {
  return Math.min(Math.max(value, lowest), highest)
}

function toCss(colour: Oklch, range: LightnessRange): string {
  const lightness = clamp(colour.lightness, range.lowest, range.highest)
  const chroma = Math.min(colour.chroma, highestChroma)

  return `oklch(${lightness.toFixed(3)} ${chroma.toFixed(3)} ${colour.hue.toFixed(1)})`
}

export function chooseTeamColour(
  liveryColours: readonly RgbColour[]
): TeamColour {
  const colour: Oklch | undefined = liveryColours
    .map(toOklch)
    .find(({ chroma }) => chroma >= neutralChroma)

  if (colour === undefined) {
    return noTeamColour
  }

  return {
    light: toCss(colour, lightThemeLightness),
    dark: toCss(colour, darkThemeLightness),
  }
}
