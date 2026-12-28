export const runningOrderColumnChars = {
  position: 2,
  driver: 3,
  interval: 7,
  gap: 10,
  lastLap: 8,
  status: 5,
} as const

const cellPadding = "var(--spacing) * 3"
const edgePadding = "var(--spacing) * 1.5"

function measureColumn(chars: number, isAtEdge = false): string {
  return isAtEdge
    ? `calc(${String(chars)}ch + ${cellPadding} + ${edgePadding})`
    : `calc(${String(chars)}ch + ${cellPadding})`
}

export const runningOrderColumnWidths: readonly string[] = [
  measureColumn(runningOrderColumnChars.position, true),
  "var(--spacing)",
  measureColumn(runningOrderColumnChars.driver),
  measureColumn(runningOrderColumnChars.interval),
  measureColumn(runningOrderColumnChars.gap),
  measureColumn(runningOrderColumnChars.lastLap),
  measureColumn(runningOrderColumnChars.status, true),
]

export const runningOrderWidth = `calc(${runningOrderColumnWidths.join(" + ")})`
