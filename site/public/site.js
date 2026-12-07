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

fetch("/brand/lockup.svg")
  .then((response) => (response.ok ? response.text() : Promise.reject()))
  .then(inlineLockup)
  .catch(keepImageLockup)
