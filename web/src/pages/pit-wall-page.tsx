import type { ReactElement } from "react"

import { PageHeading } from "@/components/page-heading"
import { RunningOrder } from "@/components/running-order"
import { pitWall } from "@/lib/modes"

export function PitWallPage(): ReactElement {
  return (
    <div className="flex flex-col gap-4">
      <PageHeading title={pitWall.title} summary={pitWall.summary} />
      <div className="max-w-2xl">
        <RunningOrder />
      </div>
    </div>
  )
}
