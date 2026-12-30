import { useLayoutEffect, useState } from 'react';

export type FocusNode = (element: HTMLElement | null) => void | (() => void);

// The focus moved once the screen has been drawn again: the elements by key, and the keys to try, in order (an element
// that is gone is skipped). The keys asked for are state, drawn with the change that asks for them: the focus moves in
// that very commit, never in the effects of an older one. Each set of keys keeps one ref callback, so that a new render
// neither detaches nor attaches an element again. The keys given first are where the focus goes when the screen opens.
export const useFocus = (...first: string[]) => {
  const [nodes] = useState(() => new Map<string, HTMLElement>());
  const [callbacks] = useState(() => new Map<string, FocusNode>());
  const [wanted, setWanted] = useState<{ keys: string[] } | null>(first.length > 0 ? { keys: first } : null);
  useLayoutEffect(() => {
    wanted?.keys.map(key => nodes.get(key)).find(element => element?.isConnected)?.focus();
  }, [nodes, wanted]);
  return {
    nodeOf: (...keys: string[]): FocusNode => {
      const id = keys.join('\n');
      const known = callbacks.get(id);
      if (known) {
        return known;
      }
      const callback: FocusNode = element => {
        if (!element) {
          return;
        }
        keys.forEach(key => nodes.set(key, element));
        return () => keys.filter(key => nodes.get(key) === element).forEach(key => nodes.delete(key));
      };
      callbacks.set(id, callback);
      return callback;
    },
    // Called with the state change that draws the element: the focus goes there once it is drawn.
    focusOn: (...keys: string[]) => setWanted({ keys })
  };
};
