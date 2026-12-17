import type { ReactElement } from "react"
import { Link } from "react-router"

import { PageHeading } from "@/components/page-heading"
import { driving } from "@/lib/modes"

export function NotFoundPage(): ReactElement {
  return (
    <div className="flex flex-col gap-4">
      <PageHeading
        title="Page Not Found"
        summary="There's nothing at this address."
      />
      <Link
        to={driving.path}
        className="text-sm text-link underline underline-offset-4"
      >
        Go to {driving.title}
      </Link>
    </div>
  )
}
