import { useEffect, useRef } from 'react';

export type FocusNode = (element: HTMLElement | null) => void;

// The focus the Svelte front moves with `await tick(); element?.focus()`: the elements by key, and the keys to try, in
// order, once the screen has been drawn again (an element that is gone is skipped).
export function useFocus() {
  const nodes = useRef(new Map<string, HTMLElement>());
  const wanted = useRef<string[]>([]);
  useEffect(() => {
    if (wanted.current.length === 0) {
      return;
    }
    const target = wanted.current.map(key => nodes.current.get(key)).find(element => element?.isConnected);
    wanted.current = [];
    target?.focus();
  });
  return {
    nodeOf: (key: string): FocusNode => element => {
      if (element) {
        nodes.current.set(key, element);
      } else {
        nodes.current.delete(key);
      }
    },
    // Called with the state change that draws the element: the focus goes there after the next render.
    focusOn: (...keys: string[]) => {
      wanted.current = keys;
    }
  };
}
