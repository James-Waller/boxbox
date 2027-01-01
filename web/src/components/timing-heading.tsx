import type { ReactElement } from "react"

import { HoverPopover } from "@/components/hover-popover"
import { TableHead } from "@/components/ui/table"
import { cn } from "@/lib/utils"

export interface TimingHeadingProps {
  label: string
  meaning?: string
  isLabelHidden?: boolean
  className?: string
}

export function TimingHeading({
  label,
  meaning,
  isLabelHidden = false,
  className,
}: TimingHeadingProps): ReactElement {
  return (
    <TableHead
      className={cn(
        "h-6 px-1.5 text-right font-sans text-xs font-medium tracking-wider text-muted-foreground uppercase",
        className
      )}
    >
      {isLabelHidden ? (
        <span className="sr-only">{label}</span>
      ) : meaning === undefined ? (
        label
      ) : (
        <HoverPopover label={meaning} className="uppercase">
          {label}
        </HoverPopover>
      )}
    </TableHead>
  )
}
