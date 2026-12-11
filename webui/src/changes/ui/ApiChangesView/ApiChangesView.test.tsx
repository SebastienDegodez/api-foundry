import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { ApiChangesViewModel } from '../useApiChangesViewModel/useApiChangesViewModel';
import { ApiChangesView } from './ApiChangesView';

const comparison = {
  key: 'acme/payments-contracts 42',
  versions: 'v2.4.1 → v3.0.0',
  merged: false,
  stateText: 'proposée par la pull request n°42 de acme/payments-contracts',
  address: 'https://github.com/acme/payments-contracts/pull/42',
  compared: 'comparée le 2026-12-09 à 09:50',
  note: null,
  operations: [
    { key: 'POST /refunds', operation: 'refunds.create', path: 'POST /refunds', rows: [
      { key: '0', text: 'champ reason retiré de la réponse', verdict: 'breaking', label: 'cassant' },
      { key: '1', text: 'champ facultatif metadata ajouté à la requête', verdict: 'compatible', label: 'compatible' }] },
    { key: 'GET /refunds/{id}', operation: 'refunds.get', path: 'GET /refunds/{id}', rows: [
      { key: '0', text: 'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', verdict: 'risky', label: 'risqué pour les clients' }] }
  ]
};

const viewModel = (overrides: Partial<ApiChangesViewModel> = {}): ApiChangesViewModel => ({
  label: key => `[${key}]`,
  name: 'acme-payments',
  comparisons: [comparison],
  empty: null,
  back: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('ApiChangesView', () => {
  it('writes the versions, the pull request, the date and each change under its operation with its verdict as rendered', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel()} />);
    expect(container.querySelector('section#changes h2#changes-title')?.textContent).toBe('acme-payments');
    const article = container.querySelector('article.comparison');
    expect(article?.querySelector('h3')?.textContent).toBe('v2.4.1 → v3.0.0');
    expect(article?.querySelector('.state a')?.getAttribute('href')).toBe('https://github.com/acme/payments-contracts/pull/42');
    expect(article?.querySelector('.compared')?.textContent).toBe('comparée le 2026-12-09 à 09:50');
    expect([...container.querySelectorAll('tbody')].map(group => [...group.querySelectorAll('tr')].map(row => [...row.children].map(cell => cell.textContent))))
      .toEqual([
        [['refunds.createPOST /refunds', 'champ reason retiré de la réponse', 'cassant'], ['champ facultatif metadata ajouté à la requête', 'compatible']],
        [['refunds.getGET /refunds/{id}', 'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', 'risqué pour les clients']]]);
    expect(container.querySelector('tbody th')?.getAttribute('rowspan')).toBe('2');
    expect([...container.querySelectorAll('.verdict')].map(verdict => verdict.className)).toEqual(['verdict breaking', 'verdict compatible', 'verdict risky']);
    expect(container.querySelector('.empty, .note')).toBeNull();
  });

  it('marks a merged comparison', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, merged: true, stateText: 'fusionnée le 2026-12-10 à 14:05' }] })} />);
    expect(container.querySelector('.state.merged')?.textContent).toBe('fusionnée le 2026-12-10 à 14:05');
  });

  it('says why a comparison lists no change, without a table', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, note: 'non classée', operations: [] }] })} />);
    expect(container.querySelector('.note')?.textContent).toBe('non classée');
    expect(container.querySelector('table')).toBeNull();
  });

  it('says « première version, rien à comparer » without a comparison, and only its header until the page is read', () => {
    const first = render(<ApiChangesView viewModel={viewModel({ comparisons: [], empty: 'première version, rien à comparer · importée le 2026-12-01 à 08:00' })} />);
    expect(first.container.querySelector('.empty')?.textContent).toBe('première version, rien à comparer · importée le 2026-12-01 à 08:00');
    expect(first.container.querySelector('article')).toBeNull();
    cleanup();
    const reading = render(<ApiChangesView viewModel={viewModel({ comparisons: null })} />);
    expect(reading.container.querySelector('h2')).not.toBeNull();
    expect(reading.container.querySelector('article, .empty')).toBeNull();
  });

  it('goes back to the catalogue from its crumbs', () => {
    const back = vi.fn();
    const { container } = render(<ApiChangesView viewModel={viewModel({ back })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.changes.catalogue] › [ui.changes.title] › acme-payments');
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    expect(back).toHaveBeenCalled();
  });
});
