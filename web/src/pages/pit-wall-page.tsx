import type { ReactElement } from "react"

import { RunningOrder } from "@/components/running-order"
import { pitWall } from "@/lib/modes"

export function PitWallPage(): ReactElement {
  return (
    <>
      <h1 className="sr-only">{pitWall.title}</h1>
      <RunningOrder />
    </>
  )
}
