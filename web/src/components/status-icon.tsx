import type { Icon } from "@phosphor-icons/react"
import type { ReactElement } from "react"

import { HoverPopover } from "@/components/hover-popover"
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
    <HoverPopover
      label={label}
      className="flex size-7 items-center justify-center"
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
    </HoverPopover>
  )
}
