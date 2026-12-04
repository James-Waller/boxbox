import type { ReactElement } from "react"

export interface PageHeadingProps {
  title: string
  summary: string
}

export function PageHeading({
  title,
  summary,
}: PageHeadingProps): ReactElement {
  return (
    <div className="flex flex-col gap-1">
      <h1 className="font-heading text-lg font-medium">{title}</h1>
      <p className="text-sm text-muted-foreground">{summary}</p>
    </div>
  )
}
