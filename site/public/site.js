const lockup = document.querySelector(".lockup")

const inlineLockup = (markup) => {
  const parsed = new DOMParser().parseFromString(markup, "image/svg+xml")
  const svg = parsed.documentElement
  if (svg.nodeName !== "svg" || parsed.querySelector("parsererror")) {
    return
  }
  svg.querySelector("style")?.remove()
  svg.setAttribute("role", "img")
  svg.setAttribute("aria-label", "BoxBox")
  lockup.replaceChildren(svg)
}

const keepImageLockup = () => {}

// Workaround: Safari ignores the prefers-color-scheme rules in an SVG shown as an image and draws its fallback colours, so the lockup is inlined for the page's CSS to colour. https://bugs.webkit.org/show_bug.cgi?id=199134
fetch("/brand/lockup.svg")
  .then((response) => (response.ok ? response.text() : Promise.reject()))
  .then(inlineLockup)
  .catch(keepImageLockup)
