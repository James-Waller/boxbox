import type { ReactElement, ReactNode } from "react"

import { HoverPopover } from "@/components/hover-popover"
import { TableCell } from "@/components/ui/table"
import type { DriverEntry } from "@/lib/live-message"

export interface DriverCellProps {
  driver: DriverEntry | undefined
}

function shortenDriver(driver: DriverEntry | undefined): string | null {
  if (driver === undefined) {
    return null
  }

  if (driver.code !== null) {
    return driver.code
  }

  return driver.raceNumber === null ? null : `#${String(driver.raceNumber)}`
}

export function DriverCell({ driver }: DriverCellProps): ReactElement {
  const shortName: string | null = shortenDriver(driver)
  const name: string | null = driver?.name ?? null
  const label: ReactNode = shortName ?? (
    <span aria-hidden className="text-muted-foreground">
      ---
    </span>
  )

  return (
    <TableCell className="truncate px-1.5 py-0">
      {name !== null ? (
        <HoverPopover label={name}>{label}</HoverPopover>
      ) : shortName !== null ? (
        shortName
      ) : (
        <>
          {label}
          <span className="sr-only">Driver not known yet</span>
        </>
      )}
    </TableCell>
  )
}
