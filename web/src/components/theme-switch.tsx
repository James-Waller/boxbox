import type { ReactElement } from "react"
import {
  DesktopIcon,
  MoonIcon,
  SunIcon,
  type Icon,
} from "@phosphor-icons/react"

import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { SidebarMenuButton } from "@/components/ui/sidebar"
import { isTheme, themes, useTheme, type Theme } from "@/lib/theme"

const themeLabels: Record<Theme, string> = {
  light: "Light",
  dark: "Dark",
  system: "System",
}

const themeIcons: Record<Theme, Icon> = {
  light: SunIcon,
  dark: MoonIcon,
  system: DesktopIcon,
}

export function ThemeSwitch(): ReactElement {
  const { theme, setTheme } = useTheme()
  const CurrentIcon = themeIcons[theme]

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={<SidebarMenuButton tooltip="Theme" />}
        aria-label="Theme"
      >
        <CurrentIcon />
        <span>Theme: {themeLabels[theme]}</span>
      </DropdownMenuTrigger>
      <DropdownMenuContent side="top" align="start">
        <DropdownMenuRadioGroup
          value={theme}
          onValueChange={(value: unknown) => {
            if (isTheme(value)) {
              setTheme(value)
            }
          }}
        >
          {themes.map((option) => {
            const OptionIcon = themeIcons[option]

            return (
              <DropdownMenuRadioItem key={option} value={option} closeOnClick>
                <OptionIcon />
                {themeLabels[option]}
              </DropdownMenuRadioItem>
            )
          })}
        </DropdownMenuRadioGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
