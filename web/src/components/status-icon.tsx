import type { Icon } from "@phosphor-icons/react"
import type { ReactElement } from "react"

import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"
import { cn } from "@/lib/utils"

export type Signal = "good" | "quiet" | "problem"

export interface StatusIconProps {
  icon: Icon
  signal: Signal
  label: string
  isSpinning?: boolean
}

const signalColours: Record<Signal, string> = {
  good: "text-(--success)",
  quiet: "text-muted-foreground",
  problem: "text-(--danger)",
}

export function StatusIcon({
  icon: StatusGlyph,
  signal,
  label,
  isSpinning = false,
}: StatusIconProps): ReactElement {
  return (
    <Popover>
      <PopoverTrigger
        openOnHover
        aria-label={label}
        className="flex size-7 items-center justify-center outline-none focus-visible:ring-2 focus-visible:ring-ring"
      >
        <StatusGlyph
          aria-hidden
          weight="bold"
          className={cn(
            "size-4",
            signalColours[signal],
            isSpinning && "motion-safe:animate-spin"
          )}
        />
      </PopoverTrigger>
      <PopoverContent className="w-auto px-2.5 py-1.5">{label}</PopoverContent>
    </Popover>
  )
}
