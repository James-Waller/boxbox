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
      className={cn("w-28 py-0 text-right font-mono tabular-nums", className)}
    >
      {children}
    </TableCell>
  )
}
