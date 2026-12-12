import { copyFileSync, cpSync, rmSync } from "node:fs"
import { join } from "node:path"

const repositoryRoot = join(import.meta.dirname, "..")
const brandSource = join(repositoryRoot, "assets", "brand")
const tokensSource = join(repositoryRoot, "web", "src", "tokens.css")
const brandTarget = join(import.meta.dirname, "public", "brand")

rmSync(brandTarget, { recursive: true, force: true })
cpSync(brandSource, brandTarget, { recursive: true })
copyFileSync(tokensSource, join(brandTarget, "tokens.css"))
