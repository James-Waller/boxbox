import type { ReactElement } from "react"

import { PageHeading } from "@/components/page-heading"
import { driving } from "@/lib/modes"

export function DrivingPage(): ReactElement {
  return <PageHeading title={driving.title} summary={driving.summary} />
}
