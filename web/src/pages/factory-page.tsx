import type { ReactElement } from "react"

import { PageHeading } from "@/components/page-heading"
import { factory } from "@/lib/modes"

export function FactoryPage(): ReactElement {
  return <PageHeading title={factory.title} summary={factory.summary} />
}
