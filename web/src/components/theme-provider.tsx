import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type ReactElement,
  type ReactNode,
} from "react"

import { isTheme, ThemeContext, type Theme, type ThemeState } from "@/lib/theme"

const colourSchemeQuery = "(prefers-color-scheme: dark)"

type ResolvedTheme = Exclude<Theme, "system">

function getSystemTheme(): ResolvedTheme {
  return window.matchMedia(colourSchemeQuery).matches ? "dark" : "light"
}

// Without this, every themed colour animates at once when the theme changes.
function disableTransitionsTemporarily(): () => void {
  const style = document.createElement("style")
  style.appendChild(
    document.createTextNode(
      "*,*::before,*::after{-webkit-transition:none!important;transition:none!important}"
    )
  )
  document.head.appendChild(style)

  return () => {
    // Reading computed style forces the theme's styles to apply before transitions return.
    window.getComputedStyle(document.body)
    requestAnimationFrame(() => {
      requestAnimationFrame(() => {
        style.remove()
      })
    })
  }
}

export interface ThemeProviderProps {
  children: ReactNode
  defaultTheme?: Theme
  storageKey?: string
  disableTransitionOnChange?: boolean
}

export function ThemeProvider({
  children,
  defaultTheme = "system",
  storageKey = "theme",
  disableTransitionOnChange = true,
}: ThemeProviderProps): ReactElement {
  const [theme, setThemeState] = useState<Theme>(() => {
    const storedTheme = localStorage.getItem(storageKey)

    return isTheme(storedTheme) ? storedTheme : defaultTheme
  })

  const setTheme = useCallback(
    (nextTheme: Theme): void => {
      localStorage.setItem(storageKey, nextTheme)
      setThemeState(nextTheme)
    },
    [storageKey]
  )

  const applyTheme = useCallback(
    (nextTheme: Theme): void => {
      const root = document.documentElement
      const resolvedTheme =
        nextTheme === "system" ? getSystemTheme() : nextTheme
      const restoreTransitions = disableTransitionOnChange
        ? disableTransitionsTemporarily()
        : null

      root.classList.remove("light", "dark")
      root.classList.add(resolvedTheme)

      restoreTransitions?.()
    },
    [disableTransitionOnChange]
  )

  useEffect(() => {
    applyTheme(theme)

    if (theme !== "system") {
      return undefined
    }

    const mediaQuery = window.matchMedia(colourSchemeQuery)
    const handleChange = (): void => {
      applyTheme("system")
    }

    mediaQuery.addEventListener("change", handleChange)

    return (): void => {
      mediaQuery.removeEventListener("change", handleChange)
    }
  }, [theme, applyTheme])

  // Keeps other tabs on the same device in step when the theme changes in one.
  useEffect(() => {
    const handleStorageChange = (event: StorageEvent): void => {
      if (event.storageArea !== localStorage || event.key !== storageKey) {
        return
      }

      setThemeState(isTheme(event.newValue) ? event.newValue : defaultTheme)
    }

    window.addEventListener("storage", handleStorageChange)

    return (): void => {
      window.removeEventListener("storage", handleStorageChange)
    }
  }, [defaultTheme, storageKey])

  const value = useMemo<ThemeState>(
    () => ({ theme, setTheme }),
    [theme, setTheme]
  )

  return <ThemeContext value={value}>{children}</ThemeContext>
}
