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
      { key: '1', text: 'champ facultatif metadata ajouté à la requête', verdict: 'compatible', label: 'compatible' }],
      consumers: 'billing-service, checkout-service', seen: true },
    { key: 'GET /refunds/{id}', operation: 'refunds.get', path: 'GET /refunds/{id}', rows: [
      { key: '0', text: 'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', verdict: 'risky', label: 'risqué pour les clients' }],
      consumers: 'aucun consommateur vu dans le trafic', seen: false }
  ],
  replay: null
};

const replay = {
  opened: 'PR de rejeu ouverte le 2026-12-10', address: 'https://github.com/acme/payments-contracts/pull/101',
  examples: '61 exemples, pas encore importés', imported: false, withdrawn: null
};

const viewModel = (overrides: Partial<ApiChangesViewModel> = {}): ApiChangesViewModel => ({
  label: key => `[${key}]`,
  name: 'acme-payments',
  comparisons: [comparison],
  empty: null,
  verification: null,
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
        [['refunds.createPOST /refunds', 'champ reason retiré de la réponse', 'cassant', 'billing-service, checkout-service'],
          ['champ facultatif metadata ajouté à la requête', 'compatible']],
        [['refunds.getGET /refunds/{id}', 'PARTIALLY_REFUNDED ajoutée à l\'énumération status de la réponse', 'risqué pour les clients',
          'aucun consommateur vu dans le trafic']]]);
    expect(container.querySelector('tbody th')?.getAttribute('rowspan')).toBe('2');
    expect([...container.querySelectorAll('thead th')].map(header => header.textContent))
      .toEqual(['[ui.changes.operation]', '[ui.changes.change]', '[ui.changes.verdict]', '[ui.changes.consumers]']);
    expect([...container.querySelectorAll('td.consumers')].map(cell => [cell.getAttribute('rowspan'), cell.className]))
      .toEqual([['2', 'consumers'], ['1', 'consumers none']]);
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

  it('shows the replay pull request of the version, its link and its examples, and those of removed operations apart', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, replay }] })} />);
    expect(container.querySelector('.replay a')?.getAttribute('href')).toBe('https://github.com/acme/payments-contracts/pull/101');
    expect(container.querySelector('.replay')?.textContent).toBe('PR de rejeu ouverte le 2026-12-10 · 61 exemples, pas encore importés');
    cleanup();
    const imported = { ...replay, examples: '61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20', imported: true, withdrawn: '3 exemples d\'opérations retirées, non rejoués' };
    const later = render(<ApiChangesView viewModel={viewModel({ comparisons: [{ ...comparison, replay: imported }] })} />);
    expect(later.container.querySelector('.replay .imported')?.textContent).toBe('61 exemples disponibles sur le mock de la v3.0.0 depuis le 2026-12-10 à 11:20');
    expect(later.container.querySelector('.replay .withdrawn')?.textContent).toBe('3 exemples d\'opérations retirées, non rejoués');
  });

  it('dates the last verification of the page and marks it « ancienne »', () => {
    const { container } = render(<ApiChangesView viewModel={viewModel({ verification: { text: 'vérifiée le 2026-12-20 à 06:00', stale: 'ancienne' } })} />);
    expect(container.querySelector('.verified')?.textContent).toBe('vérifiée le 2026-12-20 à 06:00 · ancienne');
    expect(container.querySelector('.verified .stale')?.textContent).toBe('ancienne');
  });

  it('goes back to the catalogue from its crumbs', () => {
    const back = vi.fn();
    const { container } = render(<ApiChangesView viewModel={viewModel({ back })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.changes.catalogue] › [ui.changes.title] › acme-payments');
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    expect(back).toHaveBeenCalled();
  });
});
