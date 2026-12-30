import { act, cleanup, render, screen } from '@testing-library/react';
import { useState } from 'react';
import { afterEach, describe, expect, it } from 'vitest';
import { useFocus } from './useFocus';

type Actions = { open: () => void; again: () => void };

// A screen whose title is drawn with the change that asks for its focus, or that opens on it.
const Screen = ({ first = [], onReady }: { first?: string[]; onReady?: (actions: Actions) => void }) => {
  const { nodeOf, focusOn } = useFocus(...first);
  const [shown, setShown] = useState(first.length > 0);
  const [, setTick] = useState(0);
  onReady?.({
    open: () => {
      setShown(true);
      focusOn('gone', 'title');
    },
    again: () => setTick(tick => tick + 1)
  });
  return <>{shown ? <h2 tabIndex={-1} ref={nodeOf('title')}>Title</h2> : null}<button type="button">Other</button></>;
};

afterEach(cleanup);

describe('useFocus', () => {
  it('goes to the first element that is there once it is drawn, and a later render does not take it back', () => {
    let actions!: Actions;
    render(<Screen onReady={value => { actions = value; }} />);
    act(() => actions.open());
    expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Title' }));
    act(() => screen.getByRole('button', { name: 'Other' }).focus());
    act(() => actions.again());
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Other' }));
  });

  it('opens on the element given first', () => {
    render(<Screen first={['title']} />);
    expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Title' }));
  });
});
