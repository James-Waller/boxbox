import { readFileSync } from "node:fs"
import { resolve } from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig, type Plugin } from "vite"

const kestrelDefaultUrl = "http://localhost:5000"
const faviconFileName = "favicon.svg"
const faviconSource = resolve(
  import.meta.dirname,
  "../assets/brand/mark-small.svg"
)

function brandFavicon(): Plugin {
  return {
    name: "boxbox:brand-favicon",
    configureServer(server): void {
      server.middlewares.use(`/${faviconFileName}`, (_request, response) => {
        response.setHeader("Content-Type", "image/svg+xml")
        response.end(readFileSync(faviconSource))
      })
    },
    generateBundle(): void {
      this.emitFile({
        type: "asset",
        fileName: faviconFileName,
        source: readFileSync(faviconSource),
      })
    },
  }
}

export default defineConfig({
  plugins: [react(), tailwindcss(), brandFavicon()],
  resolve: {
    alias: {
      "@": resolve(import.meta.dirname, "./src"),
    },
  },
  build: {
    outDir: resolve(import.meta.dirname, "../src/BoxBox/wwwroot"),
    emptyOutDir: true,
  },
  server: {
    proxy: {
      "/api": kestrelDefaultUrl,
      "/health": kestrelDefaultUrl,
    },
  },
})
