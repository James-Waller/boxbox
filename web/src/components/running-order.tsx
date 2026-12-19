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
import { cn } from "@/lib/utils"

const headingClassName =
  "h-9 text-right text-xs font-medium tracking-wider text-muted-foreground uppercase"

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
      <div className="border bg-card px-4 py-10 text-center text-sm text-muted-foreground">
        No cars on track yet. Start a session in the game and the running order
        fills in here.
      </div>
    )
  }

  return (
    <div
      className={cn(
        "border bg-card transition-opacity",
        !isConnected && "opacity-60"
      )}
    >
      <Table>
        <TableHeader>
          <TableRow className="hover:bg-transparent">
            <TableHead className={headingClassName}>Pos</TableHead>
            <TableHead className={headingClassName} />
            <TableHead className={cn(headingClassName, "text-left")}>
              Driver
            </TableHead>
            <TableHead className={headingClassName}>Interval</TableHead>
            <TableHead className={headingClassName}>Gap</TableHead>
            <TableHead className={headingClassName}>Last Lap</TableHead>
            <TableHead className={headingClassName}>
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
