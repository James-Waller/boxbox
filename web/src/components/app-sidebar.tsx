import type { ReactElement } from "react"
import { Link, useLocation } from "react-router"

import { Lockup } from "@/components/lockup"
import { SidebarButton } from "@/components/sidebar-button"
import { ThemeSwitch } from "@/components/theme-switch"
import {
  Sidebar,
  SidebarContent,
  SidebarFooter,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuItem,
  SidebarRail,
  useSidebar,
} from "@/components/ui/sidebar"
import { modes } from "@/lib/modes"

export function AppSidebar(): ReactElement {
  const { pathname } = useLocation()
  const { setOpenMobile } = useSidebar()

  return (
    <Sidebar collapsible="icon">
      <SidebarHeader className="h-12 items-start justify-center overflow-hidden p-0 pl-4">
        <Lockup className="h-8.5 w-auto shrink-0 transition-[translate,clip-path] duration-(--sidebar-duration) ease-(--sidebar-easing) [clip-path:var(--lockup-clip-expanded)] group-data-[collapsible=icon]:translate-x-(--lockup-shift-collapsed) group-data-[collapsible=icon]:[clip-path:var(--lockup-clip-collapsed)]" />
      </SidebarHeader>
      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupLabel>Modes</SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu>
              {modes.map((mode) => (
                <SidebarMenuItem key={mode.path}>
                  <SidebarButton
                    render={
                      <Link
                        to={mode.path}
                        onClick={() => {
                          setOpenMobile(false)
                        }}
                      />
                    }
                    isActive={pathname === mode.path}
                    tooltip={mode.title}
                    className="data-active:bg-primary/4 data-active:font-semibold data-active:text-primary data-active:shadow-[inset_3px_0_0_var(--primary)] data-active:hover:bg-primary/4 data-active:hover:text-primary data-active:active:bg-primary/4 data-active:active:text-primary dark:data-active:bg-primary/10 dark:data-active:hover:bg-primary/10 dark:data-active:active:bg-primary/10"
                  >
                    <mode.icon />
                    <span>{mode.title}</span>
                  </SidebarButton>
                </SidebarMenuItem>
              ))}
            </SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
      </SidebarContent>
      <SidebarFooter>
        <SidebarMenu>
          <SidebarMenuItem>
            <ThemeSwitch />
          </SidebarMenuItem>
        </SidebarMenu>
      </SidebarFooter>
      <SidebarRail />
    </Sidebar>
  )
}
