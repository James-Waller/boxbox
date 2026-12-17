import type { ComponentProps, ReactElement } from "react"

import { SidebarMenuButton } from "@/components/ui/sidebar"
import { cn } from "@/lib/utils"

export type SidebarButtonProps = ComponentProps<typeof SidebarMenuButton>

export function SidebarButton({
  className,
  ...props
}: SidebarButtonProps): ReactElement {
  return (
    <SidebarMenuButton
      className={cn(
        "whitespace-nowrap group-data-[collapsible=icon]:w-full! [&>span:last-child]:text-clip",
        className
      )}
      {...props}
    />
  )
}
