{
  const themes = ["light", "dark", "system"]

  const readStoredTheme = () => {
    try {
      return localStorage.getItem("theme")
    } catch {
      return null
    }
  }

  const storedTheme = readStoredTheme()
  const theme = themes.includes(storedTheme) ? storedTheme : "system"
  const systemTheme = matchMedia("(prefers-color-scheme: dark)").matches
    ? "dark"
    : "light"

  document.documentElement.classList.add(
    theme === "system" ? systemTheme : theme
  )
}
