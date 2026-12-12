const darkScheme = matchMedia("(prefers-color-scheme: dark)")

const applyColourScheme = () => {
  document.documentElement.classList.toggle("dark", darkScheme.matches)
}

applyColourScheme()
darkScheme.addEventListener("change", applyColourScheme)
