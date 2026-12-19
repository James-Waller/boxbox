export const runningOrderColumnChars = {
  position: 2,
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

export const runningOrderColumnWidths: readonly (string | undefined)[] = [
  measureColumn(runningOrderColumnChars.position, true),
  "var(--spacing)",
  undefined,
  measureColumn(runningOrderColumnChars.interval),
  measureColumn(runningOrderColumnChars.gap),
  measureColumn(runningOrderColumnChars.lastLap),
  measureColumn(runningOrderColumnChars.status, true),
]
