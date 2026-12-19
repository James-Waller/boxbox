import { StrictMode } from "react"
import { createRoot } from "react-dom/client"
import { BrowserRouter } from "react-router"

import "./index.css"
import { App } from "@/app"
import { ThemeProvider } from "@/components/theme-provider"
import { connectToBoxBox } from "@/lib/live-connection"

const root = document.getElementById("root")

if (root === null) {
  throw new Error("The page has no #root element to render into")
}

connectToBoxBox()

createRoot(root).render(
  <StrictMode>
    <BrowserRouter>
      <ThemeProvider>
        <App />
      </ThemeProvider>
    </BrowserRouter>
  </StrictMode>
)
