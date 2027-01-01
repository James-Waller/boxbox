import type { ReactElement, ReactNode } from "react"

import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"
import { cn } from "@/lib/utils"

export interface HoverPopoverProps {
  label: string
  children: ReactNode
  className?: string
}

export function HoverPopover({
  label,
  children,
  className,
}: HoverPopoverProps): ReactElement {
  return (
    <Popover>
      <PopoverTrigger
        openOnHover
        aria-label={label}
        className={cn(
          "outline-none focus-visible:ring-2 focus-visible:ring-ring",
          className
        )}
      >
        {children}
      </PopoverTrigger>
      <PopoverContent className="w-auto px-2.5 py-1.5">{label}</PopoverContent>
    </Popover>
  )
}
