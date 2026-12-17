import lockupSource from "@brand/lockup.svg?raw"
import type { ReactElement } from "react"

import { cn } from "@/lib/utils"

const lockup = new DOMParser().parseFromString(
  lockupSource,
  "image/svg+xml"
).documentElement
lockup.querySelector("style")?.remove()

const lockupViewBox = lockup.getAttribute("viewBox") ?? undefined
const lockupShapes = lockup.innerHTML

export interface LockupProps {
  className?: string
}

export function Lockup({ className }: LockupProps): ReactElement {
  return (
    <svg
      xmlns="http://www.w3.org/2000/svg"
      viewBox={lockupViewBox}
      role="img"
      aria-label="BoxBox"
      className={cn(
        "[&_.ac]:fill-brand-ember [&_.fg]:fill-foreground",
        className
      )}
      dangerouslySetInnerHTML={{ __html: lockupShapes }}
    />
  )
}
