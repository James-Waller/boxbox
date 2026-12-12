import js from "@eslint/js"
import globals from "globals"
import reactHooks from "eslint-plugin-react-hooks"
import reactRefresh from "eslint-plugin-react-refresh"
import tseslint from "typescript-eslint"
import { defineConfig } from "eslint/config"

export default defineConfig([
  {
    files: ["**/*.{ts,tsx}"],
    extends: [
      js.configs.recommended,
      tseslint.configs.recommended,
      reactHooks.configs.flat.recommended,
      reactRefresh.configs.vite,
    ],
    languageOptions: {
      globals: globals.browser,
    },
    rules: {
      "@typescript-eslint/explicit-function-return-type": "error",
      // Code has no comments, so an empty catch alone marks a failure that is safe to ignore.
      "no-empty": ["error", { allowEmptyCatch: true }],
    },
  },
  {
    files: ["public/theme.js"],
    extends: [js.configs.recommended],
    languageOptions: {
      globals: globals.browser,
      // A classic script, as a module would run too late to set the theme before the first paint.
      sourceType: "script",
    },
  },
  {
    // Written by shadcn add, which overwrites them, so they stay as the registry ships them.
    files: ["src/components/ui/**"],
    rules: {
      "@typescript-eslint/explicit-function-return-type": "off",
      "react-hooks/set-state-in-effect": "off",
      "react-refresh/only-export-components": "off",
    },
  },
])
