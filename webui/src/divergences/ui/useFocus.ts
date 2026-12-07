import { useEffect, useRef } from 'react';

export type FocusNode = (element: HTMLElement | null) => void;

// The focus moved once the screen has been drawn again: the elements by key, and the keys to try, in order (an element
// that is gone is skipped).
export const useFocus = () => {
  const nodes = useRef(new Map<string, HTMLElement>());
  // One callback ref per key, kept from one render to the next: React then does not detach and attach it again.
  const callbacks = useRef(new Map<string, FocusNode>());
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
    nodeOf: (key: string): FocusNode => {
      let node = callbacks.current.get(key);
      if (!node) {
        node = element => {
          if (element) {
            nodes.current.set(key, element);
          } else {
            nodes.current.delete(key);
          }
        };
        callbacks.current.set(key, node);
      }
      return node;
    },
    // Called with the state change that draws the element: the focus goes there after the next render.
    focusOn: (...keys: string[]) => {
      wanted.current = keys;
    }
  };
};
