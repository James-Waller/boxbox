import type { ReactElement } from "react"

import { TableCell } from "@/components/ui/table"
import { cn } from "@/lib/utils"

export interface TimingCellProps {
  children: string | null
  className?: string
}

export function TimingCell({
  children,
  className,
}: TimingCellProps): ReactElement {
  return (
    <TableCell
      className={cn(
        "overflow-hidden px-1.5 py-0 text-right tabular-nums",
        className
      )}
    >
      {children}
    </TableCell>
  )
}
