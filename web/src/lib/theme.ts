import { createContext, useContext } from "react"

export type Theme = "light" | "dark" | "system"

export const themes: readonly Theme[] = ["light", "dark", "system"]

export const themeStorageKey = "theme"

export const defaultTheme: Theme = "system"

export function isTheme(value: unknown): value is Theme {
  return themes.includes(value as Theme)
}

export interface ThemeState {
  theme: Theme
  setTheme: (theme: Theme) => void
}

export const ThemeContext = createContext<ThemeState | undefined>(undefined)

export function useTheme(): ThemeState {
  const context = useContext(ThemeContext)

  if (context === undefined) {
    throw new Error("useTheme must be used within a ThemeProvider")
  }

  return context
}
