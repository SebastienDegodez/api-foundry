// NFR-05, the web UI half of the test of coherence between the « Changements » page of an API and its Markdown for an agent
// (EP-003-S09, AC-05). The page of acme-orders v2.4.1 → v3.0.0 is rendered from the document of reference Foundry answers
// (tests/Resources/reference/changes-context/acme-orders.changes.json), with the French labels of Foundry's message file;
// what it shows of each change (its sentence, its classification, and under a breaking change its guide published, its
// calls before and after and « relu par … le … », or « guide de migration non publié ») is compared with the Markdown
// Foundry writes from the same document (acme-orders.fr.md), which Foundry.IntegrationTest's ChangesContextParityTest pins
// to the writing of Foundry. The Markdown of acme-payments since 2.3.0 (acme-payments.since-2.3.0.fr.md), what the tool
// get_changes of API Foundry MCP answers an agent, is held to its page the same way, its versions included. A page that says other than the Markdown fails here. Elements are found by role and text.
import { cleanup, render, screen, waitFor, within } from '@testing-library/react';
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { afterAll, afterEach, beforeAll, describe, expect, it, vi } from 'vitest';
import { ApiChangesScreen } from '../../changes/ui/ApiChangesScreen/ApiChangesScreen';
import type { ApiChanges } from '../../shared/kernel/foundry';
import { labelOf } from '../../shared/kernel/labels';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { messageFile } from '../../testing/messageFile';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

// The repository, above webui/ where the tests run.
const at = (path: string) => resolve(process.cwd(), '..', path);
const reference = (file: string) => readFileSync(at(`tests/Resources/reference/changes-context/${file}`), 'utf8');
const labels = messageFile(at('src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties'));
const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);

type Guide = { explanation: string; before: string | null; after: string | null; reviewed: string };
type Change = { change: string; verdict: string; guide: Guide | 'unpublished' | null };

// The lines of the Markdown, each fenced block as one entry holding its lines.
function linesOf(markdown: string): (string | string[])[] {
  const lines: (string | string[])[] = [];
  let open: string[] | null = null;
  for (const text of markdown.split('\n')) {
    if (!open && /^`{3,}\w*$/.test(text)) {
      open = [];
    } else if (open && /^`{3,}$/.test(text)) {
      lines.push(open);
      open = null;
    } else if (open) {
      open.push(text);
    } else if (text.trim()) {
      lines.push(text);
    }
  }
  return lines;
}

// What the Markdown says of each change, in its order: the block « Changement : … », its « Classement : … », and under it
// the guide (« Guide de migration : » and its block, « Avant (…) : » and « Après (…) : » and their blocks, « relu par … »)
// or « guide de migration non publié ».
function writtenChanges(markdown: string): Change[] {
  const changes: Change[] = [];
  const line = (key: string, ...parameters: unknown[]) => label('operation.context.line', label(key), ...parameters);
  const prefix = (key: string) => line(key, '');
  // The words of a label before its first parameter: « Avant ( », « relu par ».
  const opening = (key: string) => label(key, '\u0000', '\u0000').split('\u0000')[0] ?? key;
  const lines = linesOf(markdown);
  lines.forEach((entry, index) => {
    const current = changes[changes.length - 1];
    const next = lines[index + 1];
    if (Array.isArray(entry) && entry[0]?.startsWith(prefix('ui.changes.change'))) {
      changes.push({ change: entry[0].slice(prefix('ui.changes.change').length), verdict: '', guide: null });
    } else if (current && typeof entry === 'string' && entry.startsWith(prefix('ui.changes.verdict'))) {
      current.verdict = entry.slice(prefix('ui.changes.verdict').length);
    } else if (current && entry === label('ui.migrationGuides.unpublished')) {
      current.guide = 'unpublished';
    } else if (current && entry === label('changes.context.guide') && Array.isArray(next)) {
      current.guide = { explanation: next.join('\n'), before: null, after: null, reviewed: '' };
    } else if (current?.guide && current.guide !== 'unpublished' && typeof entry === 'string' && Array.isArray(next)
      && entry.startsWith(opening('ui.migrationGuides.before'))) {
      current.guide.before = next.join('\n');
    } else if (current?.guide && current.guide !== 'unpublished' && typeof entry === 'string' && Array.isArray(next)
      && entry.startsWith(opening('ui.migrationGuides.after'))) {
      current.guide.after = next.join('\n');
    } else if (current?.guide && current.guide !== 'unpublished' && typeof entry === 'string' && entry.startsWith(opening('ui.migrationGuides.reviewed'))) {
      current.guide.reviewed = entry;
    }
  });
  return changes;
}

// The code of a figure: its text, its caption left out.
const codeOf = (figure: HTMLElement | null, caption: string) => figure ? (figure.textContent ?? '').slice(caption.length) : null;

// What the page shows of each change, row by row of its table: the sentence, the classification, and under it the guide.
function shownChanges(): Change[] {
  const rows = within(screen.getByRole('table')).getAllByRole('row').slice(1);
  const titlePrefix = label('ui.changes.guide.title', '');
  return rows.map(row => {
    const [cell, verdict] = within(row).getAllByRole('cell');
    const change = within(cell as HTMLElement).getAllByRole('paragraph')[0]?.textContent ?? '';
    const region = within(cell as HTMLElement).queryByRole('region');
    if (region) {
      const name = region.getAttribute('aria-label') ?? '';
      const before = within(region).queryByRole('figure', { name: /^Avant/ });
      const after = within(region).queryByRole('figure', { name: /^Après/ });
      return {
        change,
        verdict: verdict?.textContent ?? '',
        guide: {
          explanation: name.slice(titlePrefix.length),
          before: codeOf(before, before?.getAttribute('aria-label') ?? ''),
          after: codeOf(after, after?.getAttribute('aria-label') ?? ''),
          reviewed: within(region).getByText(/^relu par/).textContent ?? ''
        }
      };
    }
    const unpublished = within(cell as HTMLElement).queryByText(label('ui.migrationGuides.unpublished'));
    return { change, verdict: verdict?.textContent ?? '', guide: unpublished ? 'unpublished' : null };
  });
}

async function renderedPage(changed: (page: ApiChanges) => ApiChanges = page => page, name = 'acme-orders') {
  const page = changed(JSON.parse(reference(`${name}.changes.json`)) as ApiChanges);
  render(<ApiChangesScreen api={fakeFoundryApi({ apiChanges: async () => page })} name={name} labels={labels} onRefusal={vi.fn()} onBack={vi.fn()} />);
  await waitFor(() => expect(screen.getByRole('table')).toBeTruthy());
  return shownChanges();
}

describe('the « Changements » page of acme-orders and its Markdown for an agent', () => {
  const zone = process.env.TZ;
  beforeAll(() => { process.env.TZ = 'UTC'; });
  afterAll(() => { process.env.TZ = zone; });
  afterEach(cleanup);

  it('show the same three changes, the same classification and the same guides', async () => {
    const shown = await renderedPage();
    expect(shown).toHaveLength(3);
    expect(shown.map(change => typeof change.guide === 'object' && change.guide !== null)).toEqual([true, false, false]);
    expect(shown.map(change => change.guide === 'unpublished')).toEqual([false, true, false]);
    expect(writtenChanges(reference('acme-orders.fr.md'))).toEqual(shown);
  });

  it('differ as soon as the Markdown gives a change another classification', async () => {
    const shown = await renderedPage();
    const diverging = reference('acme-orders.fr.md').replace('Classement : compatible', 'Classement : cassant');
    expect(writtenChanges(diverging)).not.toEqual(shown);
  });

  it('differ as soon as the page shows a guide the Markdown says is not published', async () => {
    const shown = await renderedPage(page => {
      const [comparison] = page.comparisons;
      const status = comparison?.operations[0]?.changes[0];
      const published = comparison?.operations[1]?.changes[0];
      if (published && status) {
        published.guide = status.guide;
      }
      return page;
    });
    expect(writtenChanges(reference('acme-orders.fr.md'))).not.toEqual(shown);
  });

  it('show the changes since 2.3.0 the tool get_changes answers, under the same versions', async () => {
    const shown = await renderedPage(undefined, 'acme-payments');
    const since = reference('acme-payments.since-2.3.0.fr.md');
    expect(shown.map(change => change.verdict)).toEqual(['cassant', 'cassant', 'compatible']);
    expect(writtenChanges(since)).toEqual(shown);
    const versions = since.split('\n').find(line => line.startsWith('## v'))?.slice('## '.length) ?? '';
    expect(screen.getByRole('heading', { name: versions })).toBeTruthy();
  });

  it('differ as soon as get_changes gives another guide than the page', async () => {
    const shown = await renderedPage(undefined, 'acme-payments');
    const diverging = reference('acme-payments.since-2.3.0.fr.md').replace("l'identifiant du client.", 'son adresse.');
    expect(writtenChanges(diverging)).not.toEqual(shown);
  });
});
