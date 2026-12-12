import { cpSync, readFileSync, rmSync, writeFileSync } from "node:fs"
import { join } from "node:path"

const repositoryRoot = join(import.meta.dirname, "..")
const brandSource = join(repositoryRoot, "assets", "brand")
const tokensSource = join(repositoryRoot, "web", "src", "tokens.css")
const brandTarget = join(import.meta.dirname, "public", "brand")

const generatedTokensHeader =
  "/* Generated from web/src/tokens.css by site/copy-brand.mjs on each build. Edit web/src/tokens.css instead: changes to this copy are lost. */\n\n"

rmSync(brandTarget, { recursive: true, force: true })
cpSync(brandSource, brandTarget, { recursive: true })
writeFileSync(
  join(brandTarget, "tokens.css"),
  generatedTokensHeader + readFileSync(tokensSource, "utf8")
)
