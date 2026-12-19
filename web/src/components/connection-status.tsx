import type { ReactElement } from "react"

import type { GameStatus } from "@/lib/live-message"
import { useLive, type ConnectionState } from "@/lib/live-store"
import { cn } from "@/lib/utils"

type Signal = "good" | "waiting" | "problem"

interface StatusLine {
  label: string
  signal: Signal
}

const signalColours: Record<Signal, string> = {
  good: "bg-(--success)",
  waiting: "bg-(--warning)",
  problem: "bg-(--danger)",
}

function describeConnection(connection: ConnectionState): StatusLine {
  switch (connection) {
    case "connected":
      return { label: "Connected", signal: "good" }
    case "connecting":
      return { label: "Connecting to BoxBox", signal: "waiting" }
    case "reconnecting":
      return { label: "Reconnecting to BoxBox", signal: "problem" }
  }
}

function describeGame({
  listenerState,
  port,
  isReceiving,
}: GameStatus): StatusLine {
  switch (listenerState) {
    case "portBusy":
      return { label: `UDP port ${String(port)} in use`, signal: "problem" }
    case "reopening":
      return { label: `Reopening UDP port ${String(port)}`, signal: "problem" }
    default:
      return isReceiving
        ? { label: "Receiving from the game", signal: "good" }
        : { label: "Waiting for the game", signal: "waiting" }
  }
}

export function ConnectionStatus(): ReactElement {
  const connection = useLive((state) => state.connection)
  const status = useLive((state) => state.status)
  const lines = [describeConnection(connection)]

  if (connection === "connected" && status !== null) {
    lines.push(describeGame(status))
  }

  return (
    <div role="status" className="flex items-center gap-4 text-xs">
      {lines.map(({ label, signal }) => (
        <span key={label} className="flex items-center gap-1.5">
          <span
            aria-hidden
            className={cn("size-1.5 rounded-full", signalColours[signal])}
          />
          {label}
        </span>
      ))}
    </div>
  )
}
