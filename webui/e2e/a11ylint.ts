import { appendFile, mkdir, readFile } from 'node:fs/promises';
import path from 'node:path';
import { expect, test as base, type Page, type Route } from '@playwright/test';

// RGAA check of every journey: at the end of each test, @a11ylint/core audits the page the test left open (the
// standalone page, its shadow root included). A violation fails the test; every finding goes to a Markdown audit,
// a11ylint-report/audit.md, which CI appends to the summary of the job.
//
// The library runs in the browser, in its "virtual" mode: the page describes its images, links, form fields,
// headings and texts (through the shadow roots, where `document.querySelector` does not reach), and the library
// judges them. Its modules are served from node_modules under /__a11ylint/; its audit generator, which needs Node,
// is replaced by an empty class (the Markdown is written here).

export const REPORT = path.resolve('a11ylint-report/audit.md');
const LIBRARY = path.resolve('node_modules/@a11ylint/core/build');
const MODULES = '/__a11ylint/';

type Finding = { element: string; rule: string; ruleLink: string; message: string };
type Audit = {
  findings: Finding[];
  doctypeFirst: boolean;
  headingsBackUp: string[];
  // Each heading with the id of the closest section holding it.
  headingSections: Array<{ heading: string; section: string }>;
  checked: Record<string, number>;
};

// Findings accepted for now, each with its reason. A known finding is still written to the audit, marked as known.
const KNOWN: ReadonlyArray<{ rule: string; reason: string; matches: (finding: Finding, audit: Audit) => boolean }> = [
  {
    rule: 'RGAA - 8.1.3',
    // The library reports "doctype should be first" when the first node IS the doctype (its test is inverted). The
    // finding is known only when this page's doctype really comes first.
    reason: 'inverted test in the library',
    matches: (_, audit) => audit.doctypeFirst
  },
  {
    rule: 'RGAA - 9.1.1',
    // The library reports any jump of more than one level, also when a heading closes deeper sections and goes back up
    // (an h4 followed by an h2), which the hierarchy allows. Known only for such a heading; a level skipped going
    // down (an h2 followed by an h4) still fails.
    reason: 'a heading going back up, which the library reads as a skipped level',
    matches: (finding, audit) => audit.headingsBackUp.includes(finding.element)
  },
  {
    rule: 'RGAA - 9.1.1',
    // The page of an operation (section #operations) picks its heading levels for their look: the groups of its side
    // menu are h3 right under the top bar's h1, and its side cards put an h4 eyebrow around the API's h2. Fixing it
    // means new levels with restyled headings, a change of the screen to make with its mock-up, not in this check.
    reason: 'heading levels of the operation page, to restructure with its styles',
    matches: (finding, audit) =>
      audit.headingSections.some(entry => entry.heading === finding.element && entry.section === 'operations')
  }
];

export const test = base.extend<{ rgaa: void }>({
  rgaa: [
    async ({ page }, use, testInfo) => {
      await use();
      if (page.isClosed() || !page.url().startsWith('http')) return;
      const result = await audit(page);
      const failing = result.findings.filter(finding => !known(finding, result));
      await report(testInfo.titlePath.join(' › '), page.url(), result);
      expect(failing, `RGAA findings on ${page.url()} (see ${path.relative(process.cwd(), REPORT)})`).toEqual([]);
    },
    { auto: true }
  ]
});

export { expect };

export async function audit(page: Page): Promise<Audit> {
  await page.route(`**${MODULES}**`, serveLibrary);
  const results = await page.evaluate(async modules => {
    const { Core } = (await import(/* @vite-ignore */ `${modules}core.js`)) as {
      Core: new () => { run: (input: unknown) => Record<string, Finding[]> };
    };
    type Finding = { element: string; rule: string; ruleLink: string; message: string };

    // Every element of the document and of the shadow roots below it, in document order.
    const all: Element[] = [];
    const walk = (root: Document | ShadowRoot) => {
      root.querySelectorAll('*').forEach(element => {
        all.push(element);
        if (element.shadowRoot) walk(element.shadowRoot);
      });
    };
    walk(document);

    const visible = (element: Element) =>
      element.getClientRects().length > 0 && getComputedStyle(element).visibility !== 'hidden';
    const hidden = (element: Element) => element.closest('[aria-hidden="true"], [hidden], [inert]') !== null;
    const attribute = (element: Element, name: string) => element.getAttribute(name) ?? undefined;

    // Any CSS colour as rgb(r, g, b), the text composited over its background (the library reads rgb() only).
    const canvas = document.createElement('canvas').getContext('2d', { willReadFrequently: true })!;
    const paint = (...colors: string[]) => {
      canvas.clearRect(0, 0, 1, 1);
      colors.forEach(color => {
        canvas.fillStyle = color;
        canvas.fillRect(0, 0, 1, 1);
      });
      const [red, green, blue] = canvas.getImageData(0, 0, 1, 1).data;
      return `rgb(${red}, ${green}, ${blue})`;
    };
    const parentOf = (element: Element) => element.parentElement ?? ((element.getRootNode() as ShadowRoot).host ?? null);
    const backgroundOf = (element: Element): string[] => {
      const layers: string[] = [];
      for (let current: Element | null = element; current; current = parentOf(current)) {
        const color = getComputedStyle(current).backgroundColor;
        layers.unshift(color);
        if (paint('rgb(0, 0, 0)', color) === paint('rgb(255, 255, 255)', color)) return layers;
      }
      return ['rgb(255, 255, 255)', ...layers];
    };
    const ownText = (element: Element) =>
      Array.from(element.childNodes).some(node => node.nodeType === Node.TEXT_NODE && node.textContent?.trim());

    const images = all
      .filter(element => ['img', 'area', 'svg'].includes(element.localName) && !hidden(element))
      .filter(element => !['presentation', 'none'].includes(element.getAttribute('role') ?? ''))
      // An image whose alt is empty is decorative (RGAA 1.2), not an image that carries information (RGAA 1.1).
      .filter(element => element.getAttribute('alt') !== '')
      .map(element => ({
        type: element.localName,
        alt: attribute(element, 'alt'),
        title: attribute(element, 'title') ?? element.querySelector(':scope > title')?.textContent ?? undefined,
        ariaLabel: attribute(element, 'aria-label'),
        ariaLabelledby: element.getAttribute('aria-labelledby'),
        role: attribute(element, 'role'),
        outerHTML: element.outerHTML
      }));
    const links = all
      .filter(element => (element.localName === 'a' && element.hasAttribute('href')) || element.getAttribute('role') === 'link')
      .filter(element => !hidden(element))
      .map(element => ({
        type: 'link',
        href: attribute(element, 'href'),
        textContent:
          element.textContent?.trim() ||
          Array.from(element.querySelectorAll('img[alt], [aria-label]'))
            .map(inner => inner.getAttribute('alt') ?? inner.getAttribute('aria-label'))
            .join(' '),
        title: attribute(element, 'title'),
        ariaLabel: attribute(element, 'aria-label'),
        ariaLabelledby: element.getAttribute('aria-labelledby'),
        role: attribute(element, 'role'),
        outerHTML: element.outerHTML
      }));
    const formFields = all
      .filter(element => ['input', 'select', 'textarea'].includes(element.localName))
      .filter(element => (element as HTMLInputElement).type !== 'hidden' && !hidden(element))
      .map(element => {
        const root = element.getRootNode() as Document | ShadowRoot;
        const named = (sibling: Element | null) =>
          sibling?.localName === 'button' &&
          Boolean(sibling.getAttribute('aria-label') || sibling.getAttribute('aria-labelledby') || sibling.textContent?.trim());
        const labelFor = element.id ? root.querySelector(`label[for="${CSS.escape(element.id)}"]`) : null;
        // A label that holds the field names it too (implicit label); the library knows label[for] only, so the text
        // of that label is passed as the field's accessible name.
        const holder = labelFor ? null : element.closest('label');
        return {
          type: element.localName,
          id: element.id || undefined,
          ariaLabel: attribute(element, 'aria-label') ?? (holder?.textContent?.trim() || undefined),
          ariaLabelledby: attribute(element, 'aria-labelledby'),
          title: attribute(element, 'title'),
          outerHTML: element.outerHTML,
          hasLabelFor: labelFor !== null,
          labelForId: labelFor?.getAttribute('for') ?? undefined,
          hasAdjacentButton: [element.previousElementSibling, element.nextElementSibling].some(
            sibling => sibling?.localName === 'button'
          ),
          adjacentButtonHasValidLabel: named(element.previousElementSibling) || named(element.nextElementSibling),
          hasHiddenLabel: false
        };
      });
    const headings = all
      .filter(element => /^h[1-6]$/.test(element.localName) || element.getAttribute('role') === 'heading')
      .filter(element => visible(element) && !hidden(element))
      .map((element, index) => ({
        type: 'heading',
        tagName: element.tagName,
        textContent: element.textContent ?? '',
        role: attribute(element, 'role'),
        ariaLevel: element.getAttribute('aria-level'),
        outerHTML: element.outerHTML,
        index
      }));
    const levelOf = (heading: { tagName: string; ariaLevel: string | null }) =>
      /^H[1-6]$/i.test(heading.tagName) ? Number(heading.tagName.slice(1)) : Number(heading.ariaLevel ?? 0);
    const headingsBackUp = headings
      .filter((heading, index) => index > 0 && levelOf(heading) < levelOf(headings[index - 1]!))
      .map(heading => heading.outerHTML);
    const colorsElements = all
      .filter(element => ownText(element) && visible(element) && !hidden(element))
      .filter(element => !(element as HTMLInputElement).disabled && !element.closest('[aria-disabled="true"]'))
      .map(element => {
        const style = getComputedStyle(element);
        const background = backgroundOf(element);
        return {
          backgroundColor: paint(...background),
          textColor: paint(...background, style.color),
          fontSize: style.fontSize,
          fontWeight: style.fontWeight,
          outerHTML: element.outerHTML.slice(0, 300)
        };
      });

    const found: Record<string, Finding[]> = new Core().run({
      mode: 'virtual',
      document,
      images,
      frames: [],
      links,
      formFields,
      headings,
      colorsElements
    });
    return {
      findings: Object.values(found).flat(),
      doctypeFirst: document.firstChild?.nodeType === Node.DOCUMENT_TYPE_NODE,
      headingsBackUp,
      headingSections: all
        .filter(element => /^h[1-6]$/.test(element.localName))
        .map(element => ({ heading: element.outerHTML, section: element.closest('section[id]')?.id ?? '' })),
      checked: {
        images: images.length,
        links: links.length,
        'form fields': formFields.length,
        headings: headings.length,
        texts: colorsElements.length
      }
    };
  }, MODULES);
  await page.unroute(`**${MODULES}**`, serveLibrary);
  return results;
}

async function serveLibrary(route: Route) {
  const file = new URL(route.request().url()).pathname.slice(MODULES.length);
  const body = file === 'audit/generateAudit.js' ? 'export class AuditGenerator {}' : await readFile(path.join(LIBRARY, file), 'utf8');
  await route.fulfill({ contentType: 'text/javascript', body });
}

function knownEntry(finding: Finding, audit: Audit) {
  return KNOWN.find(entry => entry.rule === finding.rule && entry.matches(finding, audit));
}

function known(finding: Finding, audit: Audit) {
  return knownEntry(finding, audit) !== undefined;
}

async function report(title: string, url: string, audit: Audit) {
  await mkdir(path.dirname(REPORT), { recursive: true });
  const { findings, checked } = audit;
  const lines = findings.map(finding => {
    const entry = knownEntry(finding, audit);
    const tag = entry ? ` (known: ${entry.reason})` : '';
    const element = finding.element.replaceAll(/\s+/g, ' ').slice(0, 160).replaceAll('`', "'");
    return `- [${finding.rule}](${finding.ruleLink})${tag}: ${finding.message} — \`${element}\``;
  });
  const verdict = findings.length === 0 ? '- No finding.' : lines.join('\n');
  const scope = Object.entries(checked)
    .map(([kind, count]) => `${count} ${kind}`)
    .join(', ');
  const address = new URL(url);
  await appendFile(REPORT, `### ${title}\n\n${address.pathname}${address.search}${address.hash}: ${scope} checked\n\n${verdict}\n\n`);
}
