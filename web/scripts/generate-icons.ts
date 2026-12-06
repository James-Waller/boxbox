import { Buffer } from "node:buffer"
import { copyFileSync, mkdirSync, readFileSync, writeFileSync } from "node:fs"
import { dirname, resolve } from "node:path"
import { Resvg } from "@resvg/resvg-js"

interface IconImage {
  svg: string
  size: number
}

const repositoryRoot = resolve(import.meta.dirname, "../..")
const brandDirectory = resolve(repositoryRoot, "assets/brand")

const icoHeaderLength = 6
const icoEntryLength = 16
const icoLargestByteSize = 256

function renderPng({ svg, size }: IconImage): Buffer {
  const source = readFileSync(resolve(brandDirectory, svg))
  const resvg = new Resvg(source, { fitTo: { mode: "width", value: size } })

  return Buffer.from(resvg.render().asPng())
}

function packIco(images: IconImage[]): Buffer {
  const pngs = images.map(renderPng)
  const header = Buffer.alloc(icoHeaderLength + icoEntryLength * images.length)
  header.writeUInt16LE(1, 2)
  header.writeUInt16LE(images.length, 4)

  let imageOffset = header.length
  images.forEach(({ size }, index) => {
    const entry = icoHeaderLength + icoEntryLength * index
    const byteSize = size % icoLargestByteSize
    header.writeUInt8(byteSize, entry)
    header.writeUInt8(byteSize, entry + 1)
    header.writeUInt16LE(1, entry + 4)
    header.writeUInt16LE(32, entry + 6)
    header.writeUInt32LE(pngs[index].length, entry + 8)
    header.writeUInt32LE(imageOffset, entry + 12)
    imageOffset += pngs[index].length
  })

  return Buffer.concat([header, ...pngs])
}

function prepareTarget(path: string): string {
  const target = resolve(repositoryRoot, path)
  mkdirSync(dirname(target), { recursive: true })
  console.log(`Writing ${path}`)

  return target
}

function write(path: string, data: Buffer): void {
  writeFileSync(prepareTarget(path), data)
}

const smallMarkSizes = [16, 32].map((size) => ({ svg: "mark-small.svg", size }))
const markSizes = [48, 256].map((size) => ({ svg: "mark.svg", size }))

write("src/BoxBox/boxbox.ico", packIco([...smallMarkSizes, ...markSizes]))
write("web/public/favicon.ico", packIco(smallMarkSizes))
copyFileSync(
  resolve(brandDirectory, "mark-small.svg"),
  prepareTarget("web/public/favicon.svg")
)

for (const size of [192, 512]) {
  write(
    `web/public/icons/maskable-${size}.png`,
    renderPng({ svg: "icon-maskable.svg", size })
  )
}
