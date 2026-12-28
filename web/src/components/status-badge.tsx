import type { ReactElement } from "react"

import { Badge } from "@/components/ui/badge"
import type { PitStatus, ResultStatus } from "@/lib/live-message"
import { cn } from "@/lib/utils"

export interface StatusBadgeProps {
  resultStatus: ResultStatus | null
  pitStatus: PitStatus | null
}

const resultLabels: Record<ResultStatus, string | null> = {
  running: null,
  finished: "FIN",
  didNotFinish: "DNF",
  disqualified: "DSQ",
  notClassified: "NC",
  retired: "RET",
}

export function StatusBadge({
  resultStatus,
  pitStatus,
}: StatusBadgeProps): ReactElement | null {
  const resultLabel: string | null =
    resultStatus === null ? null : resultLabels[resultStatus]
  const isInPits =
    resultLabel === null &&
    (pitStatus === "inPitLane" || pitStatus === "inPitBox")
  const label: string | null = isInPits ? "PIT" : resultLabel

  if (label === null) {
    return null
  }

  return (
    <Badge
      variant="outline"
      className={cn(
        "-skew-x-12 px-1.5 font-mono font-semibold tracking-wider",
        isInPits
          ? "border-(--timing-pit) text-(--timing-pit)"
          : "border-border text-muted-foreground"
      )}
    >
      <span className="skew-x-12">{label}</span>
    </Badge>
  )
}
