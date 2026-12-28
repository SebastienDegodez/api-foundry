// NFR-05, the web UI half of the test of coherence between the fiche of an API and its context for an agent (EP-002-S02,
// AC-02, AC-03). The card of acme-payments in the catalogue and the page of the API are rendered from the documents of
// reference Foundry answers (tests/Resources/reference/api-context/acme-payments.catalogue.json and .page.json), with the
// French labels of Foundry's message file; what they show (the name and the card line, the protocol, the date of the last
// verification, « ancienne » once stale, the operations observed, the divergences, the audit, the mock and each operation) is compared with the Markdown Foundry writes from the same documents (acme-payments.fr.md),
// which Foundry.IntegrationTest's ApiContextParityTest pins to the writing of Foundry. A fiche that says other than the
// Markdown fails here. The page writes the person's time, the Markdown UTC, said so: the tests run in UTC.
import { cleanup, render, waitFor } from '@testing-library/react';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { CatalogueScreen } from '../../catalogue/ui/CatalogueScreen/CatalogueScreen';
import { OperationPageScreen } from '../../operations/ui/OperationPageScreen/OperationPageScreen';
import type { ApiPage, Catalogue } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// The repository, above webui/ where the tests run.
const at = (path: string) => resolve(process.cwd(), '..', path);
const reference = (file: string) => readFileSync(at(`tests/Resources/reference/api-context/${file}`), 'utf8');
const labels = messageFile(at('src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

type Context = { blocks: string[][]; outside: string[] };

// The Markdown as CommonMark reads its fenced code blocks: a run of three backticks or more opens one, only a run at least as
// long closes it.
function contextOf(markdown: string): Context {
  const blocks: string[][] = [];
  const outside: string[] = [];
  let open: { fence: number; lines: string[] } | null = null;
  for (const text of markdown.split('\n')) {
    const fence = /^(`{3,})[^`]*$/.exec(text)?.[1]?.length ?? 0;
    if (!open && fence > 0) {
      open = { fence, lines: [] };
    } else if (open && /^`+ *$/.test(text) && text.trim().length >= open.fence) {
      blocks.push(open.lines);
      open = null;
    } else if (open) {
      open.lines.push(text);
    } else if (text.trim()) {
      outside.push(text);
    }
  }
  return { blocks, outside };
}

const texts = (root: Element, selector: string) => [...root.querySelectorAll(selector)].map(node => node.textContent ?? '');
const first = (root: Element, selector: string) => texts(root, selector)[0] ?? '';
// A time of the page, in the person's time (UTC here), as the Markdown writes it: said in UTC.
const utc = (text: string) => text.replace(/(\d{2}:\d{2})(?!.*\d{2}:\d{2})/, '$1 UTC');

// What the fiche shows, as the Markdown writes it: the blocks of the texts of the contract (the name and the card line, the
// mock, each operation by its name, its verb and path, and its group), and the facts outside them, each dated: the protocol on
// the card, the others on the page of the API, its divergences under its tab « Qualité ». The page says
// how long ago the divergences were checked; the Markdown says it too, then their date, which the .NET half pins.
function shown(card: Element, page: Element, quality: Element): Context & { divergences: string } {
  const operations = [...page.querySelectorAll('nav.sidebar section')].flatMap(group => [...group.querySelectorAll('button.entry')]
    .map(entry => [entry.getAttribute('title') ?? '', (entry.textContent ?? '').trim(), first(group, 'h3')]));
  return {
    blocks: [[first(page, '#operations-title'), first(page, 'nav.sidebar .line')], [first(page, '.mock code')], ...operations],
    outside: [
      label('operation.context.line', label('ui.catalogue.protocol'), first(card, '.protocol')),
      label('ui.operations.verified', `${first(page, 'aside .card.api .updated dd').replace(label('ui.operations.verified', ''), '').replace(/ · .*$/, '')} UTC`)
        + (page.querySelector('aside .card.api .updated.stale') ? ` · ${label('ui.operations.stale', '').replace(/^ · /, '')}` : ''),
      utc(first(page, 'aside .card.api .traffic dd')),
      utc(first(page, 'aside .card.api .audit dd'))
    ],
    divergences: first(quality, '.divergences .fact')
  };
}

function differences(fiche: ReturnType<typeof shown>, context: Context): string[] {
  const same = (one: string[], other: string[]) => JSON.stringify(one) === JSON.stringify(other);
  return [
    ...fiche.blocks.filter(block => !context.blocks.some(written => same(written, block))).map(block => `on the fiche only: ${block.join(' | ')}`),
    ...context.blocks.filter(written => !fiche.blocks.some(block => same(written, block))).map(block => `in the Markdown only: ${block.join(' | ')}`),
    ...fiche.outside.filter(text => !context.outside.includes(text)).map(text => `fact on the fiche only: ${text}`),
    ...(context.outside.some(text => text.startsWith(`${fiche.divergences} · `)) ? [] : [`fact on the fiche only: ${fiche.divergences}`])
  ];
}

async function renderedFiche(changed: (page: ApiPage) => ApiPage = page => page) {
  const catalogue = JSON.parse(reference('acme-payments.catalogue.json')) as Catalogue;
  // The page of reference leaves out the audit and the divergences, which Foundry reads as those of the catalogue.
  const [listed] = catalogue.apis;
  const page = changed({ ...(JSON.parse(reference('acme-payments.page.json')) as ApiPage), audit: listed?.audit ?? null,
    divergences: listed?.divergences ? { api: listed.divergences, operations: [] } : null });
  const api = fakeFoundryApi({ catalogue: async () => catalogue, apiPage: async () => page });
  const { container: list } = render(<CatalogueScreen api={api} labels={labels} onRefusal={vi.fn()} onOpen={vi.fn()} />);
  const { container: fiche } = render(<OperationPageScreen api={api} name="acme-payments" labels={labels} onRefusal={vi.fn()} onBack={vi.fn()} copyText={async () => {}} />);
  const { container: quality } = render(<OperationPageScreen api={api} name="acme-payments" tab="quality" labels={labels} onRefusal={vi.fn()} onBack={vi.fn()} copyText={async () => {}} />);
  await waitFor(() => expect(quality.querySelector('.divergences .fact')).not.toBeNull());
  await waitFor(() => expect(list.querySelectorAll('article.api-card')).toHaveLength(1));
  await waitFor(() => expect(fiche.querySelectorAll('nav.sidebar button.entry')).toHaveLength(2));
  return shown(list.querySelector('article.api-card') as Element, fiche.querySelector('#operations') as Element, quality);
}

describe('the fiche of acme-payments and its context for an agent', () => {
  const zone = process.env.TZ;
  beforeAll(() => { process.env.TZ = 'UTC'; });
  afterAll(() => { process.env.TZ = zone; });
  afterEach(cleanup);

  it('show the same card line, protocol, date, traffic, divergences, audit, mock and operations', async () => {
    const fiche = await renderedFiche();
    expect(fiche.blocks).toHaveLength(4);
    expect(fiche.outside).toHaveLength(4);
    expect(differences(fiche, contextOf(reference('acme-payments.fr.md')))).toEqual([]);
  });

  it('differ as soon as the Markdown says another audit than the page', async () => {
    const fiche = await renderedFiche();
    const diverging = reference('acme-payments.fr.md').replace('2 avertissements', '3 avertissements');
    expect(differences(fiche, contextOf(diverging))).toEqual(['fact on the fiche only: audit : 0 erreur, 2 avertissements · audité le 2026-12-09 à 10:20 UTC']);
  });

  // AC-03: the page « ancienne » beyond the threshold; the Markdown of a stale fiche says « ancienne » on the same date.
  it('differ as soon as the page is « ancienne » and the Markdown is not', async () => {
    const fiche = await renderedFiche(page => ({ ...page, stale: true }));
    expect(differences(fiche, contextOf(reference('acme-payments.fr.md')))).toEqual(['fact on the fiche only: vérifié le 2026-12-09 10:20 UTC · ancienne']);
    const stale = reference('acme-payments.fr.md').replace('vérifié le 2026-12-09 10:20 UTC\n', 'vérifié le 2026-12-09 10:20 UTC · ancienne\n');
    expect(differences(fiche, contextOf(stale))).toEqual([]);
  });
});
