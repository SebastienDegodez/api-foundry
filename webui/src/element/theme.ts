import themeCss from '../theme/foundry-theme.css?inline';

// The theme sheet written for a shadow root. The default `:root` block is dropped (the fallbacks of app/App/App.css
// are Paper, and a page's own --foundry-* tokens, such as the shell's brand.css, then reach the element by
// inheritance); the element's own selectors become `:host`; the rules that look at the host page
// (`:has(microcks-foundry...)`) are left to the page, which gets the whole sheet from adoptPageTheme.
export function shadowTheme(css: string): string {
  return withoutHostRules(css.replace(/:root\s*\{[^}]*\}/, ''))
    .replace(/:root\[data-theme='deep-ink'\]/g, ":host([theme='deep-ink'])")
    .replace(/microcks-foundry\[theme='deep-ink'\]/g, ":host([theme='deep-ink'])")
    .replace(/:root/g, ':host');
}

// The styles of the components, each in a sheet beside its component (app/<Component>/<Component>.css,
// shared/<Component>/<Component>.css, <feature>/ui/<View>.css), scoped to it with `@scope`: the page frame
// (App.css) first, then the components the screens share, then the features' screens.
const colocated = import.meta.glob<string>(['../app/**/*.css', '../shared/**/*.css', '../*/ui/**/*.css'], { query: '?inline', import: 'default', eager: true });
const SHARED_FOLDERS = ['../app/App/', '../app/', '../shared/'];
// The features come after app and shared, all of them in one layer, each by path.
const layer = (path: string) => {
  const index = SHARED_FOLDERS.findIndex(folder => path.startsWith(folder));
  return index === -1 ? SHARED_FOLDERS.length : index;
};
export const componentCss = Object.keys(colocated)
  .sort((one, other) => layer(one) - layer(other) || one.localeCompare(other))
  .map(path => colocated[path])
  .join('\n');

export const elementCss = `${shadowTheme(themeCss)}\n${componentCss}`;

// Adopts the sheet into the shadow root; a browser without constructable sheets (or jsdom) gets a <style> element.
export function adoptStyles(root: ShadowRoot, css: string = elementCss): void {
  if ('adoptedStyleSheets' in root && typeof CSSStyleSheet !== 'undefined' && 'replaceSync' in CSSStyleSheet.prototype) {
    const sheet = new CSSStyleSheet();
    sheet.replaceSync(css);
    root.adoptedStyleSheets = [sheet];
    return;
  }
  const style = root.ownerDocument.createElement('style');
  style.textContent = css;
  root.prepend(style);
}

const adopted = new WeakSet<Document>();

// The theme tokens adopted once into the page that holds the element, so that a host's dark mode (Microcks) reaches the
// shadow root through the inherited --foundry-* properties.
export function adoptPageTheme(document: Document, css: string = themeCss): void {
  if (adopted.has(document) || typeof CSSStyleSheet === 'undefined' || !('replaceSync' in CSSStyleSheet.prototype)) {
    return;
  }
  const sheet = new CSSStyleSheet();
  sheet.replaceSync(css);
  document.adoptedStyleSheets = [...document.adoptedStyleSheets, sheet];
  adopted.add(document);
}

// Drops each rule whose selector holds `:has(`, from the end of the previous block to its closing brace.
function withoutHostRules(css: string): string {
  let out = '';
  let position = 0;
  let search = 0;
  for (let has = css.indexOf(':has(', search); has >= 0; has = css.indexOf(':has(', search)) {
    search = has + ':has('.length;
    const open = css.slice(search).search(/[{}]/);
    if (open < 0 || css.charAt(search + open) !== '{') continue;
    const close = css.indexOf('}', search + open);
    if (close < 0) continue;
    let start = has;
    while (start > position && css.charAt(start - 1) !== '{' && css.charAt(start - 1) !== '}') start -= 1;
    out += css.slice(position, start);
    position = close + 1;
    search = position;
  }
  return out + css.slice(position);
}
