import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { SearchResults } from './SearchResults';

const label = (key: string) => `[${key}]`;

afterEach(cleanup);

describe('SearchResults', () => {
  it('opens the result clicked, the one chosen with the arrows marked, without taking the focus from the field', () => {
    const choose = vi.fn();
    const result = { kind: 'screen' as const, key: 'screen audit', screen: 'audit', text: 'Audit' };
    render(<SearchResults label={label} results={[result]} none="" more={null} chosen={0} choose={choose} />);
    const option = screen.getByRole('option', { name: 'Audit [ui.search.screen]' });
    expect(option.getAttribute('aria-selected')).toBe('true');
    expect(fireEvent.mouseDown(option)).toBe(false);
    fireEvent.click(option);
    expect(choose).toHaveBeenCalledWith(result);
  });

  it('says nothing was found for the text typed, an option that cannot be chosen', () => {
    render(<SearchResults label={label} results={[]} none="Aucun résultat pour « xyzzy »" more={null} chosen={-1} choose={vi.fn()} />);
    expect(screen.getByRole('option').getAttribute('aria-disabled')).toBe('true');
    expect(screen.getByRole('option').textContent).toBe('Aucun résultat pour « xyzzy »');
  });

  it('shows what the catalogue found with what it is, and asks to refine a search that found more than it shows', () => {
    const choose = vi.fn();
    const found = { kind: 'field' as const, api: 'acme-payments', version: '2.1.0', owner: { kind: 'team' as const, teams: ['payments-team'] },
      operation: 'refunds.get', field: 'refundId' };
    const result = { kind: 'catalogue' as const, key: 'catalogue field', text: 'refundId dans refunds.get · acme-payments', found, what: 'Champ' };
    render(<SearchResults label={label} results={[result]} none="" more="1 résultats sur 60 : précisez la recherche" chosen={-1} choose={choose} />);
    fireEvent.click(screen.getByRole('option', { name: 'refundId dans refunds.get · acme-payments Champ' }));
    expect(choose).toHaveBeenCalledWith(result);
    const more = screen.getByRole('option', { name: '1 résultats sur 60 : précisez la recherche' });
    expect(more.getAttribute('aria-disabled')).toBe('true');
  });
});
