import type { ReactElement } from "react"

import { PageHeading } from "@/components/page-heading"
import { pitWall } from "@/lib/modes"

export function PitWallPage(): ReactElement {
  return <PageHeading title={pitWall.title} summary={pitWall.summary} />
}
