import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type ReactElement,
  type ReactNode,
} from "react"

import {
  isTheme,
  ThemeContext,
  themeStorageKey,
  type Theme,
  type ThemeState,
} from "@/lib/theme"

const colourSchemeQuery = "(prefers-color-scheme: dark)"

type ResolvedTheme = Exclude<Theme, "system">

function getSystemTheme(): ResolvedTheme {
  return window.matchMedia(colourSchemeQuery).matches ? "dark" : "light"
}

function readStoredTheme(): Theme | null {
  try {
    const storedTheme = localStorage.getItem(themeStorageKey)

    return isTheme(storedTheme) ? storedTheme : null
  } catch {
    return null
  }
}

function storeTheme(theme: Theme): void {
  try {
    localStorage.setItem(themeStorageKey, theme)
  } catch {
    return
  }
}

function flushPendingStyles(): void {
  window.getComputedStyle(document.body)
}

function disableTransitionsTemporarily(): () => void {
  const style = document.createElement("style")
  style.appendChild(
    document.createTextNode(
      "*,*::before,*::after{-webkit-transition:none!important;transition:none!important}"
    )
  )
  document.head.appendChild(style)

  return () => {
    flushPendingStyles()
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
  disableTransitionOnChange?: boolean
}

export function ThemeProvider({
  children,
  defaultTheme = "system",
  disableTransitionOnChange = true,
}: ThemeProviderProps): ReactElement {
  const [theme, setThemeState] = useState<Theme>(
    () => readStoredTheme() ?? defaultTheme
  )

  const setTheme = useCallback((nextTheme: Theme): void => {
    storeTheme(nextTheme)
    setThemeState(nextTheme)
  }, [])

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

  useEffect(() => {
    const syncThemeFromOtherTab = (event: StorageEvent): void => {
      if (event.storageArea !== localStorage || event.key !== themeStorageKey) {
        return
      }

      setThemeState(isTheme(event.newValue) ? event.newValue : defaultTheme)
    }

    window.addEventListener("storage", syncThemeFromOtherTab)

    return (): void => {
      window.removeEventListener("storage", syncThemeFromOtherTab)
    }
  }, [defaultTheme])

  const value = useMemo<ThemeState>(
    () => ({ theme, setTheme }),
    [theme, setTheme]
  )

  return <ThemeContext value={value}>{children}</ThemeContext>
}
