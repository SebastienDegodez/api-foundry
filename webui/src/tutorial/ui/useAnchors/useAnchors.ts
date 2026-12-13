import { useEffect, useState, type RefObject } from 'react';
import { zoneOf } from '../zoneOf/zoneOf';

// The most of the window's height a block may take: above it, the block shrinks to a container nearer the element.
export const BLOCK_SHARE = 0.7;

export type Rect = { top: number; left: number; width: number; height: number };
// The block left sharp, and the element framed in it.
export type Anchor = Rect & { focus: Rect };

const rectOf = (element: HTMLElement): Rect => {
  const rect = element.getBoundingClientRect();
  return { top: rect.top, left: rect.left, width: rect.width, height: rect.height };
};
const sameRect = (a: Rect, b: Rect) => a.top === b.top && a.left === b.left && a.width === b.width && a.height === b.height;
const same = (a: Anchor | undefined, b: Anchor) => a !== undefined && sameRect(a, b) && sameRect(a.focus, b.focus);

// Where the zones of the elements named by these ids (their block, and the element framed in it) stand in the viewport, in the document or the shadow root the tutorial lives in.
// An element absent or hidden has no anchor (a zone still loading, a screen without it). Measured again, once a frame
// at most, as the page scrolls, resizes or changes.
export const useAnchors = (host: RefObject<HTMLElement | null>, targets: readonly string[]): Record<string, Anchor> => {
  const [anchors, setAnchors] = useState<Record<string, Anchor>>({});
  const wanted = targets.join(' ');
  useEffect(() => {
    const root = host.current?.getRootNode() as Document | ShadowRoot | undefined;
    const ids = wanted ? wanted.split(' ') : [];
    if (!root || ids.length === 0) {
      setAnchors(last => (Object.keys(last).length === 0 ? last : {}));
      return undefined;
    }
    let frame = 0;
    const measure = () => {
      frame = 0;
      const found: Record<string, Anchor> = {};
      for (const id of ids) {
        const zone = zoneOf(root, id, window.innerHeight * BLOCK_SHARE);
        if (zone && zone.element.getClientRects().length > 0) {
          found[id] = { ...rectOf(zone.block), focus: rectOf(zone.element) };
        }
      }
      setAnchors(last => {
        const keys = Object.keys(found);
        return keys.length === Object.keys(last).length && keys.every(id => same(last[id], found[id] as Anchor)) ? last : found;
      });
    };
    const later = () => {
      if (frame === 0) {
        frame = requestAnimationFrame(measure);
      }
    };
    measure();
    const observer = new MutationObserver(later);
    observer.observe(root, { childList: true, subtree: true, attributes: true, attributeFilter: ['hidden', 'class', 'open'] });
    window.addEventListener('scroll', later, true);
    window.addEventListener('resize', later);
    return () => {
      cancelAnimationFrame(frame);
      observer.disconnect();
      window.removeEventListener('scroll', later, true);
      window.removeEventListener('resize', later);
    };
  }, [host, wanted]);
  return anchors;
};
