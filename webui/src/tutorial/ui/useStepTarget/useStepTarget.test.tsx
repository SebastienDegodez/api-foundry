import { act, cleanup, render } from '@testing-library/react';
import { useRef } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import type { Act } from '../../application/tutorial';
import { useStepTarget } from './useStepTarget';

const Probe = ({ target, action, onAct, reveal = null }: { target: string | null; action: Act | null; onAct: () => void; reveal?: string | null }) => {
  const host = useRef<HTMLDivElement>(null);
  useStepTarget(host, target, action, onAct, reveal);
  return <div ref={host} />;
};

const element = (tag: string, id: string) => {
  const created = document.createElement(tag);
  created.id = id;
  created.scrollIntoView = vi.fn();
  document.body.append(created);
  return created;
};

afterEach(() => {
  cleanup();
  document.body.innerHTML = '';
});

describe('useStepTarget', () => {
  it('brings the element of the step into view', () => {
    const button = element('button', 'generate');
    render(<Probe target="generate" action={null} onAct={vi.fn()} />);
    expect(button.scrollIntoView).toHaveBeenCalledOnce();
  });

  it.each([[2000, false, 2], [-2000, false, 2], [300, false, 1], [2000, true, 1]])('brings it back when what loads above pushes it to %i px (the person moved: %s)', async (top, moves, times) => {
    const button = element('button', 'generate');
    render(<Probe target="generate" action={null} onAct={vi.fn()} />);
    button.getBoundingClientRect = () => new DOMRect(0, top, 100, 40);
    if (moves) window.dispatchEvent(new Event('wheel'));
    await act(async () => {
      element('section', 'loaded');
      await Promise.resolve();
    });
    expect(button.scrollIntoView).toHaveBeenCalledTimes(times);
  });

  it('goes on when the element of a click step is clicked', () => {
    const button = element('button', 'generate');
    const onAct = vi.fn();
    render(<Probe target="generate" action="click" onAct={onAct} />);
    button.click();
    expect(onAct).toHaveBeenCalledOnce();
  });

  it('goes on when a field inside the element of a change step changes, not when it is clicked', () => {
    const fieldset = element('fieldset', 'techniques');
    const box = document.createElement('input');
    box.type = 'checkbox';
    fieldset.append(box);
    const onAct = vi.fn();
    render(<Probe target="techniques" action="change" onAct={onAct} />);
    box.dispatchEvent(new Event('click', { bubbles: true }));
    expect(onAct).not.toHaveBeenCalled();
    box.dispatchEvent(new Event('change', { bubbles: true }));
    expect(onAct).toHaveBeenCalledOnce();
  });

  it('listens to an element that comes later', async () => {
    const onAct = vi.fn();
    render(<Probe target="later" action="click" onAct={onAct} />);
    await act(async () => {
      element('button', 'later');
      await Promise.resolve();
    });
    document.getElementById('later')?.click();
    expect(onAct).toHaveBeenCalledOnce();
  });

  it('does not act on a step that only shows its element', () => {
    const button = element('button', 'generate');
    const onAct = vi.fn();
    render(<Probe target="generate" action={null} onAct={onAct} />);
    button.click();
    expect(onAct).not.toHaveBeenCalled();
  });

  it('clicks the control that reveals the element of the step when the element is not in the page', () => {
    const tab = element('button', 'api-tab-changes');
    const clicked = vi.fn();
    tab.addEventListener('click', clicked);
    render(<Probe target="changes-impact-0" action={null} onAct={vi.fn()} reveal="api-tab-changes" />);
    expect(clicked).toHaveBeenCalledOnce();
  });

  it('leaves the control alone once the element of the step is in the page', () => {
    const tab = element('button', 'api-tab-changes');
    element('th', 'changes-impact-0');
    const clicked = vi.fn();
    tab.addEventListener('click', clicked);
    render(<Probe target="changes-impact-0" action={null} onAct={vi.fn()} reveal="api-tab-changes" />);
    expect(clicked).not.toHaveBeenCalled();
  });
});
