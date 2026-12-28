import { useMemo, type ReactElement } from "react"

import { RunningOrderRow } from "@/components/running-order-row"
import { TimingHeading } from "@/components/timing-heading"
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"
import type { CarTiming, DriverEntry, DriverList } from "@/lib/live-message"
import { useLive } from "@/lib/live-store"
import {
  runningOrderColumnWidths,
  runningOrderWidth,
} from "@/lib/running-order-columns"
import { cn } from "@/lib/utils"

function compareByPosition(car: CarTiming, other: CarTiming): number {
  return (
    (car.position ?? Number.MAX_SAFE_INTEGER) -
      (other.position ?? Number.MAX_SAFE_INTEGER) ||
    car.carIndex - other.carIndex
  )
}

export function RunningOrder(): ReactElement {
  const cars: readonly CarTiming[] = useLive((state) => state.cars)
  const drivers: DriverList = useLive((state) => state.drivers)
  const isConnected = useLive((state) => state.connection === "connected")

  const sortedCars: CarTiming[] = useMemo(
    () => [...cars].sort(compareByPosition),
    [cars]
  )
  const driversByCar: Map<number, DriverEntry> = useMemo(
    () => new Map(drivers.cars.map((driver) => [driver.carIndex, driver])),
    [drivers]
  )

  return (
    <div
      className={cn(
        "w-fit max-w-full border bg-card transition-opacity",
        !isConnected && "opacity-60"
      )}
    >
      <Table
        className="table-fixed font-mono text-sm"
        style={{ width: runningOrderWidth }}
      >
        <colgroup>
          {runningOrderColumnWidths.map((width, index) => (
            <col key={index} style={{ width }} />
          ))}
        </colgroup>
        {sortedCars.length > 0 && (
          <TableHeader>
            <TableRow className="hover:bg-transparent">
              <TimingHeading label="Position" isLabelHidden className="pl-3" />
              <TableHead className="h-auto p-0" />
              <TimingHeading label="Driver" isLabelHidden />
              <TimingHeading label="Int" meaning="Interval to the car ahead" />
              <TimingHeading label="Gap" meaning="Gap to the leader" />
              <TimingHeading label="Last" meaning="Last lap time" />
              <TimingHeading label="Status" isLabelHidden className="pr-3" />
            </TableRow>
          </TableHeader>
        )}
        <TableBody>
          {sortedCars.length === 0 ? (
            <TableRow className="hover:bg-transparent">
              <TableCell
                colSpan={runningOrderColumnWidths.length}
                className="px-3 py-8 text-center font-sans whitespace-normal text-muted-foreground"
              >
                No cars on track yet. Start a session in the game and the
                running order fills in here.
              </TableCell>
            </TableRow>
          ) : (
            sortedCars.map((car) => (
              <RunningOrderRow
                key={car.carIndex}
                car={car}
                driver={driversByCar.get(car.carIndex)}
                isPlayer={car.carIndex === drivers.playerCarIndex}
              />
            ))
          )}
        </TableBody>
      </Table>
    </div>
  )
}
