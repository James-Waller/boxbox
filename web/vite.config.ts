import { resolve } from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig } from "vite"

const kestrelDefaultUrl = "http://localhost:5000"

export default defineConfig({
  plugins: [react(), tailwindcss()],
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
