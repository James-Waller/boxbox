import type { CSSProperties, ReactElement } from "react"

import { StatusBadge } from "@/components/status-badge"
import { TimingCell } from "@/components/timing-cell"
import { TableCell, TableRow } from "@/components/ui/table"
import { formatGap, formatLapTime } from "@/lib/lap-time"
import type { CarTiming, DriverEntry } from "@/lib/live-message"
import { chooseTeamColour } from "@/lib/team-colour"
import { cn } from "@/lib/utils"

export interface RunningOrderRowProps {
  car: CarTiming
  driver: DriverEntry | undefined
  isPlayer: boolean
}

function nameDriver(car: CarTiming, driver: DriverEntry | undefined): string {
  return driver?.name ?? `CAR ${String(driver?.raceNumber ?? car.carIndex + 1)}`
}

export function RunningOrderRow({
  car,
  driver,
  isPlayer,
}: RunningOrderRowProps): ReactElement {
  const teamColour = chooseTeamColour(driver?.liveryColours ?? [])
  const isLeader = car.position === 1
  const isOut =
    car.resultStatus !== null &&
    car.resultStatus !== "running" &&
    car.resultStatus !== "finished"

  return (
    <TableRow
      aria-current={isPlayer || undefined}
      className={cn(
        "h-9 hover:bg-transparent",
        isOut && "text-muted-foreground",
        isPlayer &&
          "h-10 bg-muted text-sm font-bold shadow-[inset_3px_0_0_var(--foreground)] hover:bg-muted"
      )}
    >
      <TableCell
        className={cn(
          "w-10 py-0 text-right font-mono tabular-nums",
          !isPlayer && "text-muted-foreground"
        )}
      >
        {car.position}
      </TableCell>
      <TableCell className="w-3 py-0 pr-0">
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
      <TableCell className="max-w-48 truncate py-0 font-mono uppercase">
        {nameDriver(car, driver)}
      </TableCell>
      <TimingCell>
        {isLeader || car.gapToCarAheadMs === null
          ? null
          : formatGap(car.gapToCarAheadMs)}
      </TimingCell>
      <TimingCell className={cn(isLeader && "text-muted-foreground")}>
        {isLeader
          ? "Leader"
          : car.gapToLeaderMs === null
            ? null
            : formatGap(car.gapToLeaderMs)}
      </TimingCell>
      <TimingCell>
        {car.lastLapTimeMs === null ? null : formatLapTime(car.lastLapTimeMs)}
      </TimingCell>
      <TableCell className="w-14 py-0 text-right">
        <StatusBadge
          resultStatus={car.resultStatus}
          pitStatus={car.pitStatus}
        />
      </TableCell>
    </TableRow>
  )
}
