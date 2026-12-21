import { useEffect, useLayoutEffect, useRef, type RefObject } from 'react';
import type { Act } from '../../application/tutorial';
import { zoneOf } from '../zoneOf/zoneOf';
import { BLOCK_SHARE } from '../useAnchors/useAnchors';

// The element of a step, by its id, in the document or the shadow root the tutorial lives in: brought into view once
// it is there, and, for an interactive step, listened to: the tutorial goes on when the person clicks it or changes
// its value (a change inside it counts too). When the element is not in the page, the control that reveals it (the tab
// of the page of an API that holds it) is clicked, once for the step.
export const useStepTarget = (host: RefObject<HTMLElement | null>, target: string | null, action: Act | null, onAct: () => void,
  reveal: string | null = null) => {
  // The latest handler, read at the event: a new handler at each render does not look for the element again.
  const acting = useRef(onAct);
  useLayoutEffect(() => {
    acting.current = onAct;
  }, [onAct]);
  useEffect(() => {
    const root = host.current?.getRootNode() as Document | ShadowRoot | undefined;
    if (!target || !root) {
      return undefined;
    }
    let element: HTMLElement | null = null;
    const act = () => acting.current();
    const find = () => {
      const found = root.querySelector<HTMLElement>(`#${CSS.escape(target)}`);
      if (found === element) {
        return;
      }
      if (element && action) element.removeEventListener(action, act);
      element = found;
      if (!element) {
        return;
      }
      // The block centred in view, or the element itself when the block is a large region: the element to look at or
      // to use is always in view.
      const zone = zoneOf(root, target, window.innerHeight * BLOCK_SHARE) ?? { block: element, element };
      const fits = zone.block.getBoundingClientRect().height <= window.innerHeight * 0.6;
      (fits ? zone.block : zone.element).scrollIntoView?.({ block: fits ? 'center' : 'start', behavior: 'smooth' });
      if (action) element.addEventListener(action, act);
    };
    find();
    if (!element && reveal) {
      root.querySelector<HTMLElement>(`#${CSS.escape(reveal)}`)?.click();
    }
    const observer = new MutationObserver(find);
    observer.observe(root, { childList: true, subtree: true });
    return () => {
      observer.disconnect();
      if (element && action) element.removeEventListener(action, act);
    };
  }, [host, target, action, reveal]);
};
