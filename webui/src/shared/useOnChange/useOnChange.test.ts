import { renderHook } from '@testing-library/react';
import { useLayoutEffect, useState } from 'react';
import { describe, expect, it } from 'vitest';
import { useOnChange } from './useOnChange';

// Counts the changes of its inputs, and records what each committed render showed.
const counting = (committed: { input: string; other: number; changes: number }[] = []) =>
  renderHook(({ input, other }) => {
    const [changes, setChanges] = useState(0);
    useOnChange([input, other], () => setChanges(changes + 1));
    useLayoutEffect(() => {
      committed.push({ input, other, changes });
    });
    return changes;
  }, { initialProps: { input: 'a', other: 1 } });

describe('useOnChange', () => {
  it('calls nothing on the first render nor while the values stay the same', () => {
    const hook = counting();
    hook.rerender({ input: 'a', other: 1 });
    expect(hook.result.current).toBe(0);
  });

  it('calls back in the very render that commits a new value, whichever value changed', () => {
    const committed: { input: string; other: number; changes: number }[] = [];
    const hook = counting(committed);
    hook.rerender({ input: 'a', other: 2 });
    hook.rerender({ input: 'b', other: 2 });
    expect(committed).toEqual([{ input: 'a', other: 1, changes: 0 }, { input: 'a', other: 2, changes: 1 }, { input: 'b', other: 2, changes: 2 }]);
  });
});
