// The language of the element (E5.6, §11 Langues; PO 2026-12-04). The element
// offers no language or colour choice of its own. Its language is its lang
// attribute, set by the Foundry shell standalone (index.html) or by any host;
// else the host page's <html lang>, which is how Microcks gives its own when
// it has one; else the browser's; else English. Its colours are those of the
// page around it: the shell's choice standalone (its theme attribute, <html
// data-theme>), Microcks' theme inside Microcks (theme/foundry-theme.css).
export function inherits(hostPage) {
  return hostPage === 'microcks';
}

export function languageOf({ own, hostLanguage, browserLanguage }) {
  return own || hostLanguage || browserLanguage || 'en';
}

// Each change of a lang attribute: the element's own, and inside Microcks its
// page's; the answer stops it (the element is removed when the person leaves
// Foundry).
export function watchLanguage(target, onChange, Observer = globalThis.MutationObserver) {
  const observer = new Observer(onChange);
  observer.observe(target, { attributes: true, attributeFilter: ['lang'] });
  return () => observer.disconnect();
}

// Answers that may arrive out of order (labels asked twice in a row): each
// call starts a turn and answers whether that turn is still the latest.
export function latestOnly() {
  let latest = 0;
  return () => {
    const turn = ++latest;
    return () => turn === latest;
  };
}
