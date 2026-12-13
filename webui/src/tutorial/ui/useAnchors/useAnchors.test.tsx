import { act, cleanup, render } from '@testing-library/react';
import { useRef } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { useAnchors, type Anchor } from './useAnchors';

let seen: Record<string, Anchor> = {};
const Probe = ({ targets }: { targets: string[] }) => {
  const host = useRef<HTMLDivElement>(null);
  seen = useAnchors(host, targets);
  return <div ref={host} />;
};

const placed = (id: string, top = 10) => {
  const element = document.createElement('button');
  element.id = id;
  element.getBoundingClientRect = () => ({ top, left: 20, width: 30, height: 40 } as DOMRect);
  element.getClientRects = () => [{}] as unknown as DOMRectList;
  return element;
};

afterEach(() => {
  cleanup();
  document.body.innerHTML = '';
  seen = {};
  vi.unstubAllGlobals();
});

describe('useAnchors', () => {
  it('finds where each element and its block stand, leaving out the absent ones', () => {
    document.body.append(placed('techniques'), placed('generate', 90));
    render(<Probe targets={['techniques', 'generate', 'absent']} />);
    const at = (top: number) => ({ top, left: 20, width: 30, height: 40 });
    expect(seen).toEqual({ techniques: { ...at(10), focus: at(10) }, generate: { ...at(90), focus: at(90) } });
  });

  it('leaves out a hidden element', () => {
    const hidden = placed('hidden');
    hidden.getClientRects = () => [] as unknown as DOMRectList;
    document.body.append(hidden);
    render(<Probe targets={['hidden']} />);
    expect(seen).toEqual({});
  });

  it('finds an element that comes later, at the next frame', async () => {
    vi.stubGlobal('requestAnimationFrame', (callback: FrameRequestCallback) => setTimeout(() => callback(0), 0));
    render(<Probe targets={['later']} />);
    expect(seen).toEqual({});
    await act(async () => {
      document.body.append(placed('later'));
      await new Promise(resolve => setTimeout(resolve, 5));
    });
    expect(Object.keys(seen)).toEqual(['later']);
  });

  it('points at nothing without targets', () => {
    render(<Probe targets={[]} />);
    expect(seen).toEqual({});
  });
});
