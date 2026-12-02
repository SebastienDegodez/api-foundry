// The theme of a host page (E5.6): the element adopts its token sheet
// (theme/foundry-theme.css) into the document that holds it, once, so the
// host's light or dark mode reaches the shadow root through the inherited
// --foundry-* custom properties. Nothing else of the host is changed.
const adopted = new WeakSet();

export function adoptTheme(document, css, newSheet = () => new CSSStyleSheet()) {
  if (adopted.has(document)) {
    return;
  }
  const sheet = newSheet();
  sheet.replaceSync(css);
  document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
  adopted.add(document);
}

// The tokens a theme of the sheet sets, by name: { ink: '#1b2533', … }.
export function tokensOf(css, selector) {
  const start = css.indexOf(`${selector} {`);
  const block = css.slice(css.indexOf('{', start) + 1, css.indexOf('}', start));
  return Object.fromEntries([...block.matchAll(/--foundry-([\w-]+):\s*([^;]+);/g)].map(match => [match[1], match[2].trim()]));
}
