// NFR-05, the web UI half of the test of coherence between the page of an operation and its context for an agent
// (EP-002-S01, AC-05). The page of refunds.create is rendered from the document of reference Foundry answers
// (tests/Resources/reference/operation-context/refunds-create.json), with the French labels of Foundry's message file; what
// it shows (the card, the date, the mock, the operation, each field with its type and rule, each response, each example) is compared with
// the Markdown Foundry writes from the same document (refunds-create.fr.md), which Foundry.IntegrationTest's
// OperationContextParityTest pins to the writing of Foundry, and which API Foundry MCP answers byte for byte
// (ApiFoundryMcpOperationTest). A page that says other than the Markdown fails here.
import { cleanup, fireEvent, render, waitFor } from '@testing-library/react';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import type { ApiPage } from '../../../shared/kernel/foundry';
import { labelOf } from '../../../shared/kernel/labels';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { messageFile } from '../../../testing/messageFile';
import { OperationPageScreen } from '../OperationPageScreen/OperationPageScreen';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// The repository, above webui/ where the tests run.
const at = (path: string) => resolve(process.cwd(), '..', path);
const reference = (file: string) => readFileSync(at(`tests/Resources/reference/operation-context/${file}`), 'utf8');
const labels = messageFile(at('src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
const line = (key: string, text: string) => label('operation.context.line', label(key), text);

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

// What the page shows, as the Markdown writes it: the blocks of the texts of the contract, in their order, each field with the
// calls it appears in (EP-001-S11), and the dates: of the last verification, and of the traffic counted of the API and of
// the operation, which the Markdown writes in UTC, then the titles of the request and the response an agent reads.
const utc = (text: string) => text.replace(/(\d{4}-\d{2}-\d{2} \d{2}:\d{2})/, '$1 UTC');

// The line of a field, then what the line under it says: its description first when it has one, then its values.
const FIELD = 'tbody tr:not(.field-meaning)';

function meaningOf(row: Element) {
  const said = row.nextElementSibling?.matches('.field-meaning') ? texts(row.nextElementSibling, 'p') : [];
  const isValue = (text: string) => ['default', 'example'].some(key => text.startsWith(label(`ui.operations.meaning.${key}`, '')));
  return { mark: texts(row, '.deprecated-mark'), description: said.filter(text => !isValue(text)), values: said.filter(isValue) };
}

function shown(root: Element, reviewed: Reviewed[]): Context {
  const page = root.querySelector('#operations') as Element;
  const operation = page.querySelector('.operation') as Element;
  const crumbs = texts(page, 'nav.crumbs')[0]?.split(' › ') ?? [];
  const fields = [...operation.querySelectorAll(`.fields ${FIELD}`)].map(row => {
    const { mark, description, values } = meaningOf(row);
    const place = row.querySelector('.place')?.textContent;
    const name = row.querySelector('code')?.textContent ?? '';
    return [line('ui.operations.field', [name, ...(place ? [place] : []), ...mark].join(label('ui.operations.separator'))),
      line('ui.operations.type', row.querySelector('.type')?.textContent ?? ''), line('ui.operations.rule', row.querySelector('.rule')?.textContent ?? ''),
      ...description.flatMap(text => line('ui.operations.meaning.description', text).split('\n').map((written, index) => (index === 0 ? written : `  ${written}`))), ...values,
      ...[...row.querySelectorAll('.seen')].map(seen => line('ui.operations.traffic.column', seen.textContent ?? ''))];
  });
  const answers = [...operation.querySelectorAll('.answer-list > li')].map(answer => [
    label('ui.operations.examples.response', texts(answer, '.status')[0]), ...texts(answer, '.said'), ...texts(answer, '.content'),
    ...[...answer.querySelectorAll(FIELD)].flatMap(row => {
      const { mark, description, values } = meaningOf(row);
      const said = [...texts(row, 'code'), ...mark, ...texts(row, 'td'), ...values].join(label('ui.operations.separator'));
      return [said, ...description.flatMap(text => text.split('\n').map(written => `  ${written}`))];
    })
  ]);
  const automatic = [...operation.querySelectorAll('.examples ul.automatic li')].map(item => [...item.children].map(span => span.textContent ?? ''));
  const examples = [...reviewed.flatMap(example => example.blocks), ...automatic];
  return {
    blocks: [
      [texts(page, '#operations-title')[0] ?? '', texts(page, 'nav.sidebar .line')[0] ?? ''],
      [texts(page, '.mock code')[0] ?? ''],
      [...texts(page, '.title .name'), texts(page, '.title h3')[0] ?? '', ...crumbs.slice(2)],
      ...texts(page, 'p.description').map(description => description.split('\n')),
      ...texts(page, '.page .access-line dd').map(access => [access]),
      ...fields,
      ...answers,
      ...examples
    ],
    outside: [
      label('ui.operations.verified', `${texts(page, '.card.api .updated dd')[0]?.replace(label('ui.operations.verified', ''), '')} UTC`),
      ...texts(page, 'aside .card.api .traffic dd').map(utc),
      ...texts(page, '.mock .unchecked'),
      ...texts(operation, '.fields .traffic').map(utc),
      ...reviewed.flatMap(example => example.titles)
    ]
  };
}

function differences(page: Context, context: Context): string[] {
  const blocks = page.blocks.filter(block => !context.blocks.some(written => JSON.stringify(written) === JSON.stringify(block)))
    .map(block => `on the page only: ${block.join(' | ')}`);
  const extra = context.blocks.filter(written => !page.blocks.some(block => JSON.stringify(written) === JSON.stringify(block)))
    .map(block => `in the Markdown only: ${block.join(' | ')}`);
  const dates = page.outside.filter(text => !context.outside.includes(text)).map(text => `outside the blocks, on the page only: ${text}`);
  return [...blocks, ...extra, ...dates];
}

// Each reviewed example as its tab shows it (EP-001-S22): its name, then its facts in chips; every tab, « +2 » opened. Then
// its request and its response, that the Markdown holds when every value of them has an origin open to an agent (NFR-02): the
// page, read by a person, shows the others too.
const OPEN_TO_AGENTS = 'technique';

type Reviewed = { blocks: string[][]; titles: string[] };

function reviewedByTab(root: Element): Reviewed[] {
  const more = root.querySelector('.example-tabs button.more');
  if (more) {
    fireEvent.click(more);
  }
  return [...root.querySelectorAll('.example-tabs [role="tab"]')].flatMap(tab => {
    fireEvent.click(tab);
    const name = (tab.textContent ?? '').split(label('ui.operations.examples.tab', '', '').trim())[0]?.trim() ?? '';
    const open = texts(root, '.example-tabs .provenance')[0] === label('ui.operations.examples.provenance', OPEN_TO_AGENTS);
    const bodies = open ? texts(root, '.example-tabs .exchange pre code').map(body => body.split('\n')) : [];
    return [{ blocks: [[name, ...texts(root, '.example-tabs .facts li')], ...bodies], titles: open ? texts(root, '.example-tabs .exchange figcaption') : [] }];
  });
}

async function renderedPage() {
  const document = JSON.parse(reference('refunds-create.json')) as ApiPage;
  const api = fakeFoundryApi({ apiPage: async () => ({ ...document, operation: null }), operationPage: async () => document });
  const { container } = render(<OperationPageScreen api={api} name="acme-payments" operation="refunds.create" labels={labels}
    onRefusal={vi.fn()} onBack={vi.fn()} copyText={async () => {}} />);
  await waitFor(() => expect(container.querySelectorAll(`.operation .fields ${FIELD}`)).toHaveLength(4));
  return shown(container, reviewedByTab(container));
}

describe('the page of refunds.create and its context for an agent', () => {
  const zone = process.env.TZ;
  beforeAll(() => { process.env.TZ = 'UTC'; });
  afterAll(() => { process.env.TZ = zone; });
  afterEach(cleanup);

  it('show the same card, date, mock, operation, fields, types, rules, calls of the traffic, responses and examples', async () => {
    const page = await renderedPage();
    expect(page.blocks).toHaveLength(16);
    expect(page.outside).toHaveLength(6);
    expect(differences(page, contextOf(reference('refunds-create.fr.md')))).toEqual([]);
  });

  // NFR-02: the page shows a person the example made of values of the dictionary; the agent reads its name and why no value.
  it('tell apart the example an agent reads by its name alone', () => {
    const context = reference('refunds-create.fr.md');
    const document = reference('refunds-create.json');
    for (const value of ['PAY-TEMOIN-001', 'REF-TEMOIN-001']) {
      expect(document).toContain(value);
      expect(context).not.toContain(value);
    }
    expect(contextOf(context).outside.filter(text => text === label('operation.context.example.withheld'))).toHaveLength(1);
  });

  it('differ as soon as the Markdown says another type than the page', async () => {
    const page = await renderedPage();
    const diverging = reference('refunds-create.fr.md').replace('entier en centimes', 'entier');
    const rule = line('ui.operations.rule', `requis · de 1 à 99${label('ui.operations.number.group')}999${label('ui.operations.number.group')}999`);
    const said = `${line('ui.operations.meaning.description', 'Montant à rembourser.')} |   Jamais plus que le paiement.`;
    const seen = line('ui.operations.traffic.column', `1${label('ui.operations.number.group')}284 sur 1${label('ui.operations.number.group')}284 appels`);
    expect(differences(page, contextOf(diverging))).toEqual([
      `on the page only: ${line('ui.operations.field', 'amount')} | ${line('ui.operations.type', 'entier en centimes')} | ${rule} | ${said} | ${seen}`,
      `in the Markdown only: ${line('ui.operations.field', 'amount')} | ${line('ui.operations.type', 'entier')} | ${rule} | ${said} | ${seen}`
    ]);
  });

  it('differ as soon as the Markdown leaves out what the contract says of a field', async () => {
    const page = await renderedPage();
    const diverging = reference('refunds-create.fr.md').replace('Champ : reason · Abandonné', 'Champ : reason').replace(/\n {2}Le remboursement est en attente.*/, '');
    expect(differences(page, contextOf(diverging)).map(difference => difference.split(' | ')[0])).toEqual([
      'on the page only: Champ : reason · Abandonné', 'on the page only: Réponse · 201', 'in the Markdown only: Champ : reason', 'in the Markdown only: Réponse · 201'
    ]);
  });

  it('differ as soon as the Markdown says another rule of a field of a response than the page', async () => {
    const page = await renderedPage();
    const diverging = reference('refunds-create.fr.md').replace('refundId · chaîne · requis', 'refundId · chaîne · facultatif');
    expect(differences(page, contextOf(diverging)).map(difference => difference.split(' | ')[3])).toEqual(['refundId · chaîne · requis', 'refundId · chaîne · facultatif']);
  });

  it('differ as soon as the Markdown says another status of a response than the page', async () => {
    const page = await renderedPage();
    const diverging = reference('refunds-create.fr.md').replace('\nRéponse · 422\n\nTexte', '\nRéponse · 500\n\nTexte');
    expect(differences(page, contextOf(diverging))).toEqual(['outside the blocks, on the page only: Réponse · 422']);
  });

  // EP-001-S11 with EP-002-S01 (Q2): the calls of recette traffic are on the page and in the Markdown alike.
  it('differ as soon as the Markdown says other calls of the traffic than the page', async () => {
    const page = await renderedPage();
    const group = label('ui.operations.number.group');
    const diverging = reference('refunds-create.fr.md').replace(`Vu dans le trafic : 0 sur 1${group}284 appels`, `Vu dans le trafic : 3 sur 1${group}284 appels`)
      .replace('1 opération observée sur 2', '2 opérations observées sur 2');
    expect(differences(page, contextOf(diverging))).toEqual([
      `on the page only: ${line('ui.operations.field', 'currency')} | ${line('ui.operations.type', 'chaîne')} | ${line('ui.operations.rule', 'requis · parmi EUR, USD, GBP')} | Par défaut : EUR | Exemple du contrat : USD | ${line('ui.operations.traffic.column', `0 sur 1${group}284 appels`)}`,
      `in the Markdown only: ${line('ui.operations.field', 'currency')} | ${line('ui.operations.type', 'chaîne')} | ${line('ui.operations.rule', 'requis · parmi EUR, USD, GBP')} | Par défaut : EUR | Exemple du contrat : USD | ${line('ui.operations.traffic.column', `3 sur 1${group}284 appels`)}`,
      'outside the blocks, on the page only: 1 opération observée sur 2 · comptes du 2026-12-09 08:30 UTC · vu il y a 2 h 10 min'
    ]);
  });
});
