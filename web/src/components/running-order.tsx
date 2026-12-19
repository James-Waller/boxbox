import { useMemo, type ReactElement } from "react"

import { RunningOrderRow } from "@/components/running-order-row"
import {
  Table,
  TableBody,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"
import type { CarTiming } from "@/lib/live-message"
import { useLive } from "@/lib/live-store"
import { runningOrderColumnWidths } from "@/lib/running-order-columns"
import { cn } from "@/lib/utils"

const headingClassName =
  "h-8 px-1.5 text-right font-sans text-xs font-medium tracking-wider text-muted-foreground uppercase"

const cardClassName = "w-(--running-order-width) max-w-full border bg-card"

function compareByPosition(car: CarTiming, other: CarTiming): number {
  return (
    (car.position ?? Number.MAX_SAFE_INTEGER) -
      (other.position ?? Number.MAX_SAFE_INTEGER) ||
    car.carIndex - other.carIndex
  )
}

export function RunningOrder(): ReactElement {
  const cars = useLive((state) => state.cars)
  const drivers = useLive((state) => state.drivers)
  const isConnected = useLive((state) => state.connection === "connected")

  const sortedCars = useMemo(() => [...cars].sort(compareByPosition), [cars])
  const driversByCar = useMemo(
    () => new Map(drivers.cars.map((driver) => [driver.carIndex, driver])),
    [drivers]
  )

  if (sortedCars.length === 0) {
    return (
      <div
        className={cn(
          cardClassName,
          "px-3 py-8 text-center text-sm text-muted-foreground"
        )}
      >
        No cars on track yet. Start a session in the game and the running order
        fills in here.
      </div>
    )
  }

  return (
    <div
      className={cn(
        cardClassName,
        "transition-opacity",
        !isConnected && "opacity-60"
      )}
    >
      <Table className="table-fixed font-mono">
        <colgroup className="font-mono text-sm">
          {runningOrderColumnWidths.map((width, index) => (
            <col key={index} style={{ width }} />
          ))}
        </colgroup>
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead className={cn(headingClassName, "pl-3")}>
              <span className="sr-only">Position</span>
            </TableHead>
            <TableHead className="p-0" />
            <TableHead className={cn(headingClassName, "text-left")}>
              Driver
            </TableHead>
            <TableHead className={headingClassName}>Interval</TableHead>
            <TableHead className={headingClassName}>Gap</TableHead>
            <TableHead className={headingClassName}>Last Lap</TableHead>
            <TableHead className={cn(headingClassName, "pr-3")}>
              <span className="sr-only">Status</span>
            </TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>
          {sortedCars.map((car) => (
            <RunningOrderRow
              key={car.carIndex}
              car={car}
              driver={driversByCar.get(car.carIndex)}
              isPlayer={car.carIndex === drivers.playerCarIndex}
            />
          ))}
        </TableBody>
      </Table>
    </div>
  )
}
