import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { SearchResults } from './SearchResults';

const label = (key: string) => `[${key}]`;

afterEach(cleanup);

describe('SearchResults', () => {
  it('opens the result clicked, the one chosen with the arrows marked, without taking the focus from the field', () => {
    const choose = vi.fn();
    const result = { kind: 'screen' as const, key: 'screen audit', screen: 'audit', text: 'Audit' };
    render(<SearchResults label={label} results={[result]} chosen={0} choose={choose} />);
    const option = screen.getByRole('option', { name: 'Audit [ui.search.screen]' });
    expect(option.getAttribute('aria-selected')).toBe('true');
    expect(fireEvent.mouseDown(option)).toBe(false);
    fireEvent.click(option);
    expect(choose).toHaveBeenCalledWith(result);
  });

  it('says nothing was found, an option that cannot be chosen', () => {
    render(<SearchResults label={label} results={[]} chosen={-1} choose={vi.fn()} />);
    expect(screen.getByRole('option').getAttribute('aria-disabled')).toBe('true');
    expect(screen.getByRole('option').textContent).toBe('[ui.search.none]');
  });
});
