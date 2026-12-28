import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { GuideText } from './GuideText';

afterEach(() => {
  cleanup();
  vi.restoreAllMocks();
});

const shown = (text: string) => render(<GuideText text={text} label={key => key} />).container;

describe('GuideText', () => {
  it('lays out a guide', () => {
    shown('# Premier remboursement');
    expect(screen.getByRole('heading', { name: 'Premier remboursement' })).toBeTruthy();
  });

  it('shows as written a guide nobody can lay out, and leaves the page up', () => {
    vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const deep = `${'>'.repeat(20_000)} fin`;
    expect(shown(deep).textContent).toBe(deep);
  });

  it('shows as written a table of millions of cells', () => {
    const wide = `${'|a'.repeat(1000)}|\n${'|-'.repeat(1000)}|\n${'|1|\n'.repeat(5000)}`;
    expect(shown(wide).textContent).toBe(wide);
    expect(screen.queryByRole('table')).toBeNull();
  });
});
