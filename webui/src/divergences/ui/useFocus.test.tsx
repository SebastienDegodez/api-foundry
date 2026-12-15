import { act, render } from '@testing-library/react';
import { useState } from 'react';
import { describe, expect, it } from 'vitest';
import { useFocus } from './useFocus';

// A screen whose detail title is drawn only once `shown` is true, and which another state change may draw again first.
const Screen = ({ onReady }: { onReady: (actions: { open: () => void; unrelated: () => void; show: () => void }) => void }) => {
  const { nodeOf, focusOn } = useFocus();
  const [shown, setShown] = useState(false);
  const [, setTick] = useState(0);
  onReady({
    open: () => focusOn('title'),
    unrelated: () => setTick(tick => tick + 1),
    show: () => setShown(true)
  });
  return shown ? <h2 tabIndex={-1} ref={nodeOf('title')}>Title</h2> : <p>List</p>;
};

describe('useFocus', () => {
  it('keeps the wanted focus until the element is drawn, even when another render comes first', () => {
    let actions!: { open: () => void; unrelated: () => void; show: () => void };
    const { container } = render(<Screen onReady={value => { actions = value; }} />);
    act(() => {
      actions.open();
      actions.unrelated();
    });
    act(() => actions.show());
    expect(document.activeElement).toBe(container.querySelector('h2'));
  });

  it('moves the focus once: a later render does not take it back', () => {
    let actions!: { open: () => void; unrelated: () => void; show: () => void };
    const { container } = render(<><Screen onReady={value => { actions = value; }} /><button>Other</button></>);
    act(() => {
      actions.open();
      actions.show();
    });
    expect(document.activeElement).toBe(container.querySelector('h2'));
    act(() => container.querySelector('button')!.focus());
    act(() => actions.unrelated());
    expect(document.activeElement).toBe(container.querySelector('button'));
  });
});
