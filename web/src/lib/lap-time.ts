const millisecondsPerSecond = 1_000
const millisecondsPerMinute = 60 * millisecondsPerSecond

function formatSecondsAndMs(timeMs: number, secondsDigits: number): string {
  const seconds = Math.floor(
    (timeMs % millisecondsPerMinute) / millisecondsPerSecond
  )
  const milliseconds = timeMs % millisecondsPerSecond

  return `${String(seconds).padStart(secondsDigits, "0")}.${String(milliseconds).padStart(3, "0")}`
}

export function formatLapTime(timeMs: number): string {
  return `${Math.floor(timeMs / millisecondsPerMinute)}:${formatSecondsAndMs(timeMs, 2)}`
}

export function formatGap(gapMs: number): string {
  return gapMs < millisecondsPerMinute
    ? `+${formatSecondsAndMs(gapMs, 1)}`
    : `+${formatLapTime(gapMs)}`
}
