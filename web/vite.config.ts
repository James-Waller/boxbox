import { resolve } from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig, searchForWorkspaceRoot } from "vite"

const kestrelDefaultUrl = "http://localhost:5000"
const brandDirectory = resolve(import.meta.dirname, "../assets/brand")

export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      "@": resolve(import.meta.dirname, "./src"),
      "@brand": brandDirectory,
    },
  },
  build: {
    outDir: resolve(import.meta.dirname, "../src/BoxBox/wwwroot"),
    // Vite empties an outDir outside its root only when told to.
    emptyOutDir: true,
  },
  server: {
    // The client imports the logo from assets/brand, outside web/, which the dev server refuses to serve unless allowed.
    fs: {
      allow: [searchForWorkspaceRoot(import.meta.dirname), brandDirectory],
    },
    proxy: {
      // The live hub at /api/live upgrades to a WebSocket.
      "/api": { target: kestrelDefaultUrl, ws: true },
      "/health": kestrelDefaultUrl,
    },
  },
})
