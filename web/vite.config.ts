import { resolve } from "node:path"
import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig } from "vite"

// The host's default address when started with dotnet run.
const hostUrl = "http://localhost:5000"

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      "@": resolve(import.meta.dirname, "./src"),
    },
  },
  build: {
    outDir: resolve(import.meta.dirname, "../src/BoxBox/wwwroot"),
    // Vite only empties an output folder outside its root when told to.
    emptyOutDir: true,
  },
  server: {
    proxy: {
      "/api": hostUrl,
      "/health": hostUrl,
    },
  },
})
