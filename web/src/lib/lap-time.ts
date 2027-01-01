const millisecondsPerSecond = 1_000
const millisecondsPerMinute = 60 * millisecondsPerSecond
const decimalPlaces = 3

function formatTime(
  timeMs: number,
  prefix: string,
  isMinutesShown: boolean,
  maxChars: number
): string {
  const minutes = Math.floor(timeMs / millisecondsPerMinute)
  const seconds = Math.floor(
    (timeMs % millisecondsPerMinute) / millisecondsPerSecond
  )
  const wholeSeconds =
    isMinutesShown || minutes > 0
      ? `${prefix}${String(minutes)}:${String(seconds).padStart(2, "0")}`
      : `${prefix}${String(seconds)}`
  const places = Math.min(decimalPlaces, maxChars - wholeSeconds.length - 1)

  if (places <= 0) {
    return wholeSeconds
  }

  const fraction = String(timeMs % millisecondsPerSecond)
    .padStart(decimalPlaces, "0")
    .slice(0, places)

  return `${wholeSeconds}.${fraction}`
}

export function formatLapTime(timeMs: number, maxChars: number): string {
  return formatTime(timeMs, "", true, maxChars)
}

export function formatGap(gapMs: number, maxChars: number): string {
  return gapMs < 0
    ? formatTime(-gapMs, "-", false, maxChars)
    : formatTime(gapMs, "+", false, maxChars)
}
