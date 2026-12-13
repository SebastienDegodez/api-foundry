import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';
import { OperationPageView } from './OperationPageView';

afterEach(cleanup);

const viewModel = (overrides: Partial<OperationPageViewModel> = {}): OperationPageViewModel => ({
  label: (key, ...parameters) => `[${[key, ...parameters].join(' ')}]`,
  name: 'acme-payments',
  card: 'payments-team · version 2.3.0',
  verified: 'vérifié le 2026-12-09 10:40',
  stale: false,
  mockUrl: 'https://microcks.acme.internal/rest/acme-payments/2.3.0',
  copied: false,
  groups: [
    { name: 'remboursements', operations: [{ operation: 'refunds.create', key: 'POST /refunds', group: 'remboursements' }] },
    { name: 'Sans groupe', operations: [{ operation: 'GET /health', key: 'GET /health', group: null }] }
  ],
  chosen: null,
  operation: null,
  notFound: null,
  choose: vi.fn(),
  backToApi: vi.fn(),
  copy: vi.fn(),
  back: vi.fn(),
  ...overrides
});

const refunds = {
  name: 'refunds.create', key: 'POST /refunds', group: 'remboursements', rows: [
    { key: 'path paymentId', name: 'paymentId', place: 'chemin', type: 'chaîne', rule: 'requis' },
    { key: 'body amount', name: 'amount', place: null, type: 'entier en centimes', rule: 'requis · de 1 à 99 999 999' }
  ]
};

describe('OperationPageView', () => {
  it('shows the card of the API, the date of the last pass and the address of its mock to copy', () => {
    const copy = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ copy })} />);
    expect(container.querySelector('#operations-title')?.textContent).toBe('acme-payments');
    expect([...container.querySelectorAll('.card p')].map(line => line.textContent))
      .toEqual(['payments-team · version 2.3.0', 'vérifié le 2026-12-09 10:40', '[ui.operations.mock]https://microcks.acme.internal/rest/acme-payments/2.3.0[ui.operations.copy]']);
    fireEvent.click(container.querySelector('.mock button')!);
    expect(copy).toHaveBeenCalled();
    expect(container.querySelector('.copied')).toBeNull();
    expect(container.querySelector('.empty')?.textContent).toBe('[ui.operations.choose]');
  });

  it('says the copy is done, the page « ancienne », and that Foundry knows no mock address', () => {
    const { container, rerender } = render(<OperationPageView viewModel={viewModel({ copied: true, stale: true })} />);
    expect(container.querySelector('.copied')?.textContent).toBe('[ui.operations.copied]');
    expect(container.querySelector('.verified')?.className).toBe('verified stale');
    rerender(<OperationPageView viewModel={viewModel({ mockUrl: null })} />);
    expect(container.querySelector('.mock button')).toBeNull();
    expect(container.querySelector('.mock.none')?.textContent).toBe('[ui.operations.noMock]');
  });

  it('lists the operations by group and opens the one chosen', () => {
    const choose = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ choose })} />);
    expect([...container.querySelectorAll('.sidebar h3')].map(group => group.textContent)).toEqual(['remboursements', 'Sans groupe']);
    fireEvent.click(container.querySelector('.sidebar li button')!);
    expect(choose).toHaveBeenCalledWith('refunds.create');
  });

  it('shows the fields of the operation chosen under « Champ », « Type », « Règle », a parameter with its place', () => {
    const backToApi = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.create', operation: refunds, backToApi })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.operations.catalogue] › acme-payments › remboursements');
    expect(container.querySelector('.sidebar li button')?.getAttribute('aria-current')).toBe('page');
    expect([...container.querySelectorAll('.operation thead th')].map(cell => cell.textContent))
      .toEqual(['[ui.operations.field]', '[ui.operations.type]', '[ui.operations.rule]']);
    expect([...container.querySelectorAll('.operation tbody tr')].map(row => [...row.children].map(cell => cell.textContent)))
      .toEqual([['paymentIdchemin', 'chaîne', 'requis'], ['amount', 'entier en centimes', 'requis · de 1 à 99 999 999']]);
    expect(container.querySelector('.operation .key')?.textContent).toBe('POST /refunds');
    expect(container.querySelector('.empty')).toBeNull();
    fireEvent.click(container.querySelectorAll('nav.crumbs button')[1]!);
    expect(backToApi).toHaveBeenCalled();
  });

  it('says an operation has no field, and names an operation without id by its verb and path alone', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'GET /health', operation: { name: 'GET /health', key: 'GET /health', group: null, rows: [] } })} />);
    expect(container.querySelector('.operation .empty')?.textContent).toBe('[ui.operations.noField]');
    expect(container.querySelector('.operation .key')).toBeNull();
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.operations.catalogue] › acme-payments');
  });

  it('says the version in force no longer holds the operation, with the way back to the page of the API', () => {
    const backToApi = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ chosen: 'refunds.cancel', notFound: 'Opération introuvable dans la version en vigueur', backToApi })} />);
    expect(container.querySelector('.not-found')?.textContent).toBe('Opération introuvable dans la version en vigueur · [ui.operations.backToApi acme-payments]');
    expect(container.querySelector('.operation')).toBeNull();
    fireEvent.click(container.querySelector('.not-found button')!);
    expect(backToApi).toHaveBeenCalled();
  });

  it('says that no operation is described yet, and goes back to the catalogue', () => {
    const back = vi.fn();
    const { container } = render(<OperationPageView viewModel={viewModel({ groups: [], back })} />);
    expect(container.querySelector('.empty')?.textContent).toBe('[ui.operations.none]');
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    expect(back).toHaveBeenCalled();
  });

  it('shows nothing of the card before Foundry answers', () => {
    const { container } = render(<OperationPageView viewModel={viewModel({ card: null, verified: null, mockUrl: null, groups: [] })} />);
    expect([...container.querySelectorAll('.card p, .empty')]).toEqual([]);
  });
});
