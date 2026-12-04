import type { ReactElement } from "react"
import { Link, useLocation } from "react-router"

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
  SidebarMenuButton,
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
      <SidebarHeader>
        <span className="truncate px-2 py-1 font-heading text-sm font-semibold group-data-[collapsible=icon]:hidden">
          BoxBox
        </span>
      </SidebarHeader>
      <SidebarContent>
        <SidebarGroup>
          <SidebarGroupLabel>Modes</SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu>
              {modes.map((mode) => (
                <SidebarMenuItem key={mode.path}>
                  <SidebarMenuButton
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
                  >
                    <mode.icon />
                    <span>{mode.title}</span>
                  </SidebarMenuButton>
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
