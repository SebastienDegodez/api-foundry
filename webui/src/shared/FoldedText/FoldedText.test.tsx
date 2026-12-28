import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoldedText } from './FoldedText';

const label = (key: string) => key;

// jsdom lays nothing out: the heights a browser would measure are given.
const heights = (whole: number, shown: number) => {
  vi.spyOn(HTMLElement.prototype, 'scrollHeight', 'get').mockReturnValue(whole);
  vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(shown);
};

describe('a text of the contract', () => {
  afterEach(() => {
    cleanup();
    vi.restoreAllMocks();
    vi.unstubAllGlobals();
  });

  it('offers the rest of a longer text, then folds it again', () => {
    heights(200, 60);
    const { getByRole } = render(<FoldedText label={label} text="Long" />);
    const button = getByRole('button', { name: 'ui.operations.meaning.more' });
    expect(button.getAttribute('aria-expanded')).toBe('false');
    fireEvent.click(button);
    expect(getByRole('button', { name: 'ui.operations.meaning.less' }).getAttribute('aria-expanded')).toBe('true');
    fireEvent.click(button);
    expect(getByRole('button', { name: 'ui.operations.meaning.more' }).getAttribute('aria-expanded')).toBe('false');
  });

  it('offers nothing beside a text shown whole', () => {
    heights(60, 60);
    const { queryByRole } = render(<FoldedText label={label} text="Court" />);
    expect(queryByRole('button')).toBeNull();
  });

  it('measures again once its width changes, and stops when it leaves the page', () => {
    let resized = () => {};
    const disconnect = vi.fn();
    vi.stubGlobal('ResizeObserver', class {
      constructor(measure: () => void) { resized = measure; }
      observe() {}
      disconnect = disconnect;
    });
    heights(60, 60);
    const { rerender, getByRole, unmount } = render(<FoldedText label={label} text="Court" />);
    heights(90, 60);
    resized();
    rerender(<FoldedText label={label} text="Court" />);
    expect(getByRole('button', { name: 'ui.operations.meaning.more' })).toBeTruthy();
    unmount();
    expect(disconnect).toHaveBeenCalled();
  });
});
