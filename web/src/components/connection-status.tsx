import {
  BroadcastIcon,
  CircleNotchIcon,
  HourglassMediumIcon,
  LinkBreakIcon,
  LinkIcon,
  WarningIcon,
  type Icon,
} from "@phosphor-icons/react"
import type { ReactElement } from "react"

import { StatusIcon, type Signal } from "@/components/status-icon"
import type { GameStatus } from "@/lib/live-message"
import { useLive, type ConnectionState } from "@/lib/live-store"

interface StatusReading {
  icon: Icon
  signal: Signal
  label: string
  problem?: string
  isSpinning?: boolean
}

function readConnection(connection: ConnectionState): StatusReading {
  switch (connection) {
    case "connected":
      return {
        icon: LinkIcon,
        signal: "good",
        label: "Connected to BoxBox",
      }
    case "connecting":
      return {
        icon: CircleNotchIcon,
        signal: "quiet",
        label: "Connecting to BoxBox",
        isSpinning: true,
      }
    case "reconnecting":
      return {
        icon: LinkBreakIcon,
        signal: "problem",
        label: "Lost the connection to BoxBox. Reconnecting…",
        problem: "Reconnecting…",
      }
  }
}

function readGame(status: GameStatus | null): StatusReading {
  if (status === null) {
    return {
      icon: HourglassMediumIcon,
      signal: "quiet",
      label: "Waiting for BoxBox to say whether the game is sending",
    }
  }

  const port = String(status.port)

  switch (status.listenerState) {
    case "portBusy":
      return {
        icon: WarningIcon,
        signal: "problem",
        label: `UDP port ${port} is in use by another app, so BoxBox can't hear the game`,
        problem: `Port ${port} in use`,
      }
    case "reopening":
      return {
        icon: WarningIcon,
        signal: "problem",
        label: `Reopening UDP port ${port} to hear the game again`,
        problem: `Reopening port ${port}…`,
      }
    case "stopped":
      return {
        icon: WarningIcon,
        signal: "problem",
        label: "BoxBox has stopped listening for the game",
        problem: "Not listening",
      }
    case "starting":
    case "listening":
      return status.isReceiving
        ? {
            icon: BroadcastIcon,
            signal: "good",
            label: "Receiving from the game",
          }
        : {
            icon: HourglassMediumIcon,
            signal: "quiet",
            label: `Waiting for the game on UDP port ${port}`,
          }
  }
}

export function ConnectionStatus(): ReactElement {
  const connection = useLive((state) => state.connection)
  const status = useLive((state) => state.status)
  const readings = [
    readConnection(connection),
    readGame(connection === "connected" ? status : null),
  ]
  const problems = readings.flatMap(({ problem }) =>
    problem === undefined ? [] : [problem]
  )

  return (
    <div className="flex items-center gap-2 text-xs">
      <span role="status" className="text-(--danger)">
        {problems.join(" · ")}
      </span>
      <div className="flex items-center">
        {readings.map(({ icon, signal, label, isSpinning }, index) => (
          <StatusIcon
            key={index}
            icon={icon}
            signal={signal}
            label={label}
            isSpinning={isSpinning}
          />
        ))}
      </div>
    </div>
  )
}
