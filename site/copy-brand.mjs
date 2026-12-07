import { cpSync, rmSync } from "node:fs"
import { join } from "node:path"

const brandSource = join(import.meta.dirname, "..", "assets", "brand")
const brandTarget = join(import.meta.dirname, "public", "brand")

rmSync(brandTarget, { recursive: true, force: true })
cpSync(brandSource, brandTarget, { recursive: true })
