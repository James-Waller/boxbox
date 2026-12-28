import type { CSSProperties, ReactElement } from "react"

import { HoverPopover } from "@/components/hover-popover"
import { StatusBadge } from "@/components/status-badge"
import { TimingCell } from "@/components/timing-cell"
import { TableCell, TableRow } from "@/components/ui/table"
import { formatGap, formatLapTime } from "@/lib/lap-time"
import type { CarTiming, DriverEntry } from "@/lib/live-message"
import { runningOrderColumnChars } from "@/lib/running-order-columns"
import { chooseTeamColour, type TeamColour } from "@/lib/team-colour"
import { cn } from "@/lib/utils"

export interface RunningOrderRowProps {
  car: CarTiming
  driver: DriverEntry | undefined
  isPlayer: boolean
}

function codeDriver(car: CarTiming, driver: DriverEntry | undefined): string {
  return driver?.code ?? `CAR ${String(driver?.raceNumber ?? car.carIndex + 1)}`
}

export function RunningOrderRow({
  car,
  driver,
  isPlayer,
}: RunningOrderRowProps): ReactElement {
  const teamColour: TeamColour = chooseTeamColour(driver?.liveryColours ?? [])
  const isLeader = car.position === 1
  const code = codeDriver(car, driver)
  const name: string | null = driver?.name ?? null
  const isOut =
    car.resultStatus !== null &&
    car.resultStatus !== "running" &&
    car.resultStatus !== "finished"

  return (
    <TableRow
      aria-current={isPlayer || undefined}
      className={cn(
        "h-9 text-xs hover:bg-transparent",
        isOut && "text-muted-foreground",
        isPlayer &&
          "h-10 bg-muted text-sm font-bold shadow-[inset_3px_0_0_var(--foreground)] hover:bg-muted"
      )}
    >
      <TableCell
        className={cn(
          "py-0 pr-1.5 pl-3 text-right tabular-nums",
          !isPlayer && "text-muted-foreground"
        )}
      >
        {car.position}
      </TableCell>
      <TableCell className="p-0">
        <span
          aria-hidden
          className="block h-4 w-1 bg-(--team-light) dark:bg-(--team-dark)"
          style={
            {
              "--team-light": teamColour.light,
              "--team-dark": teamColour.dark,
            } as CSSProperties
          }
        />
      </TableCell>
      <TableCell className="truncate px-1.5 py-0">
        {name === null ? (
          code
        ) : (
          <HoverPopover label={name}>{code}</HoverPopover>
        )}
      </TableCell>
      <TimingCell>
        {isLeader || car.gapToCarAheadMs === null
          ? null
          : formatGap(car.gapToCarAheadMs, runningOrderColumnChars.interval)}
      </TimingCell>
      <TimingCell className={cn(isLeader && "text-muted-foreground")}>
        {isLeader
          ? "Leader"
          : car.gapToLeaderMs === null
            ? null
            : formatGap(car.gapToLeaderMs, runningOrderColumnChars.gap)}
      </TimingCell>
      <TimingCell>
        {car.lastLapTimeMs === null
          ? null
          : formatLapTime(car.lastLapTimeMs, runningOrderColumnChars.lastLap)}
      </TimingCell>
      <TableCell className="py-0 pr-3 pl-1.5 text-right">
        <StatusBadge
          resultStatus={car.resultStatus}
          pitStatus={car.pitStatus}
        />
      </TableCell>
    </TableRow>
  )
}
