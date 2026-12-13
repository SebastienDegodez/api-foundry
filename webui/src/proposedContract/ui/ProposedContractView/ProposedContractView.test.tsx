import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ProposedContractView } from './ProposedContractView';
import type { ProposedContractViewModel } from '../useProposedContractViewModel/useProposedContractViewModel';

const viewModel = (overrides: Partial<ProposedContractViewModel> = {}): ProposedContractViewModel => ({
  label: key => `[${key}]`,
  name: 'loyalty-points',
  facts: { version: 'v0.1.0', owner: 'loyalty-team', review: 'contrat proposé : en revue depuis le 2026-12-04', rejected: false },
  operations: [
    { key: 'POST /points', operation: 'POST /points', fields: [
      { key: 'request customerId', path: 'customerId', place: 'request', required: 'oui', types: 'string' },
      { key: 'response 201 balance', path: 'balance', place: 'response 201', required: 'oui', types: 'integer' }] },
    { key: 'GET /points', operation: 'GET /points', fields: [] }],
  empty: null,
  back: vi.fn(),
  ...overrides
});

afterEach(cleanup);

describe('ProposedContractView', () => {
  it('marks the contract proposed and not verified, with its version, its team, the dated review and its shape by operation', () => {
    const { container } = render(<ProposedContractView viewModel={viewModel()} />);
    expect(container.querySelector('section#proposed-contract')?.getAttribute('aria-labelledby')).toBe('proposed-contract-title');
    expect(container.querySelector('h2#proposed-contract-title')?.textContent).toBe('loyalty-points');
    expect(container.querySelector('header .unverified')?.textContent).toBe('[ui.proposedContract.unverified]');
    expect([...container.querySelectorAll('dl.facts > *')].map(item => item.textContent)).toEqual([
      '[ui.proposedContract.version]', 'v0.1.0', '[ui.proposedContract.owner]', 'loyalty-team',
      '[ui.proposedContract.review]', 'contrat proposé : en revue depuis le 2026-12-04']);
    expect(container.querySelector('dd.review.rejected')).toBeNull();
    expect(container.querySelector('p.note')?.textContent).toBe('[ui.proposedContract.note]');
    expect([...container.querySelectorAll('article.operation h3')].map(title => title.textContent)).toEqual(['POST /points', 'GET /points']);
    expect([...container.querySelectorAll('article.operation:first-of-type thead th')].map(cell => cell.textContent)).toEqual([
      '[ui.proposedContract.field]', '[ui.proposedContract.place]', '[ui.proposedContract.required]', '[ui.proposedContract.types]']);
    expect([...container.querySelectorAll('article.operation:first-of-type tbody tr')].map(row => [...row.children].map(cell => cell.textContent))).toEqual([
      ['customerId', 'request', 'oui', 'string'], ['balance', 'response 201', 'oui', 'integer']]);
    expect(container.querySelector('article.operation:last-of-type table')).toBeNull();
    expect(container.querySelector('.empty')).toBeNull();
  });

  it('marks a rejected review apart', () => {
    const { container } = render(<ProposedContractView viewModel={viewModel({
      facts: { version: 'v0.1.0', owner: 'labelling-team', review: 'contrat proposé : rejeté le 2026-12-06', rejected: true } })} />);
    expect(container.querySelector('dd.review.rejected')?.textContent).toBe('contrat proposé : rejeté le 2026-12-06');
  });

  it('says that the catalogue holds no proposed contract for this name, without marking it proposed', () => {
    const { container } = render(<ProposedContractView viewModel={viewModel({ facts: null, operations: null, empty: 'Aucun contrat proposé' })} />);
    expect(container.querySelector('.empty')?.textContent).toBe('Aucun contrat proposé');
    expect(container.querySelector('.unverified, dl, .note, article')).toBeNull();
  });

  it('goes back to the catalogue from the crumbs', () => {
    const back = vi.fn();
    const { container } = render(<ProposedContractView viewModel={viewModel({ back })} />);
    expect(container.querySelector('nav.crumbs')?.textContent).toBe('[ui.proposedContract.catalogue] › [ui.proposedContract.title] › loyalty-points');
    fireEvent.click(container.querySelector('nav.crumbs button')!);
    expect(back).toHaveBeenCalled();
  });
});
