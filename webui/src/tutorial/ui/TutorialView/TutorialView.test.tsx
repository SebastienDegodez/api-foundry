import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { panelPlace, TutorialView } from './TutorialView';
import type { TutorialViewModel } from '../useTutorialViewModel/useTutorialViewModel';

const viewModel = (over: Partial<TutorialViewModel> = {}): TutorialViewModel => ({
  label: (key, ...parameters) => `[${key}${parameters.length ? ` ${parameters.join(' ')}` : ''}]`, tourTitle: 'Deliver examples',
  title: 'Pick the contract', position: 'Step 1 of 8', target: null, reveal: null, action: null, yourTurn: null, hint: null,
  text: 'Every example follows the contract.\n\nPick Order API 1.3 in the list.', marks: [], onJump: vi.fn(),
  elsewhere: false, first: false, last: false, primary: '[ui.tutorial.next]', onPrimary: vi.fn(), onPrevious: vi.fn(), onNext: vi.fn(), onShow: vi.fn(), onClose: vi.fn(), ...over
});

function zone(id: string, rect: { top: number; left: number; width: number; height: number }) {
  const element = document.createElement('div');
  element.id = id;
  element.getBoundingClientRect = () => rect as DOMRect;
  element.getClientRects = () => [{}] as unknown as DOMRectList;
  element.scrollIntoView = vi.fn();
  document.body.append(element);
  return element;
}

afterEach(() => {
  cleanup();
  document.body.innerHTML = '';
});

describe('TutorialView', () => {
  it('writes the step, its tour and its position, and moves the focus to its heading', () => {
    render(<TutorialView viewModel={viewModel()} />);
    expect(screen.getByText(/Pick Order API 1.3 in the list/).textContent).toBe('Every example follows the contract.\n\nPick Order API 1.3 in the list.');
    expect(screen.queryByRole('term')).toBeNull();
    expect(screen.getByRole('dialog', { name: 'Pick the contract' }).getAttribute('aria-modal')).toBe('false');
    expect(screen.getByText('Deliver examples')).toBeTruthy();
    expect(screen.getByText('Step 1 of 8')).toBeTruthy();
    expect(document.activeElement).toBe(screen.getByRole('heading', { name: 'Pick the contract' }));
  });

  it('blurs the page around the element of the step, circles it and places the panel beside it', () => {
    zone('step-contract', { top: 100, left: 50, width: 200, height: 40 });
    const { container } = render(<TutorialView viewModel={viewModel({ target: 'step-contract' })} />);
    const blur = [...container.querySelectorAll<HTMLElement>('.tutorial-blur')];
    expect(blur.map(pane => [pane.style.top, pane.style.left])).toEqual([['0px', '0px'], ['148px', '0px'], ['92px', '0px'], ['92px', '258px']]);
    expect([blur[0]?.style.height, blur[2]?.style.width, blur[2]?.style.height]).toEqual(['92px', '42px', '56px']);
    const halo = container.querySelector<HTMLElement>('.tutorial-halo');
    expect(halo?.style.top).toBe('92px');
    expect(halo?.getAttribute('aria-hidden')).toBe('true');
    const dialog = screen.getByRole('dialog');
    expect([dialog.style.top, dialog.style.left, dialog.className]).toEqual(['100px', '274px', 'tutorial anchored']);
  });

  it('leaves the card of a control sharp and frames the control in it', () => {
    const card = document.createElement('section');
    card.getBoundingClientRect = () => ({ top: 100, left: 40, width: 500, height: 300 } as DOMRect);
    const select = document.createElement('select');
    select.id = 'microcks-api';
    select.getBoundingClientRect = () => ({ top: 200, left: 60, width: 400, height: 30 } as DOMRect);
    select.getClientRects = () => [{}] as unknown as DOMRectList;
    card.append(select);
    document.body.append(card);
    const { container } = render(<TutorialView viewModel={viewModel({ target: 'microcks-api', action: 'change' })} />);
    const blur = [...container.querySelectorAll<HTMLElement>('.tutorial-blur')];
    expect([blur[0]?.style.height, blur[1]?.style.top]).toEqual(['92px', '408px']);
    const halo = container.querySelector<HTMLElement>('.tutorial-halo');
    expect([halo?.style.top, halo?.style.height, halo?.className]).toEqual(['192px', '46px', 'tutorial-halo act']);
    // Placed from the card, not the control: under the control there was room, beside the card there is none.
    expect(screen.getByRole('dialog').style.right).toBe('24px');
  });

  it('numbers every zone of a page tour, over the blur and in the panel, and goes straight to the one picked', () => {
    zone('findings-title', { top: 300, left: 40, width: 400, height: 30 });
    zone('fix-title', { top: 500, left: 40, width: 400, height: 30 });
    const marks = [
      { target: 'findings-title', number: 2, title: 'Findings', current: true, index: 1 },
      { target: 'fix-title', number: 3, title: 'The fix', current: false, index: 2 },
      { target: 'missing', number: 4, title: 'Hidden', current: false, index: 3 }
    ];
    const vm = viewModel({ target: 'findings-title', marks });
    const { container } = render(<TutorialView viewModel={vm} />);
    const floating = [...container.querySelectorAll<HTMLElement>('.tutorial-mark')];
    expect(floating.map(mark => [mark.textContent, mark.title, mark.style.top, mark.style.left, mark.getAttribute('aria-hidden')]))
      .toEqual([['2', 'Findings', '279px', '19px', 'true'], ['3', 'The fix', '479px', '19px', 'true']]);
    const zones = screen.getByRole('navigation', { name: '[ui.tutorial.zones]' });
    const current = within(zones).getByRole('button', { name: '2 Findings' });
    expect(current.getAttribute('aria-current')).toBe('step');
    expect(within(zones).getAllByRole('button').map(button => button.textContent)).toEqual(['2', '3', '4']);
    fireEvent.click(within(zones).getByRole('button', { name: '3 The fix' }));
    floating[1]?.click();
    expect(vm.onJump).toHaveBeenCalledTimes(2);
    expect(vm.onJump).toHaveBeenCalledWith(2);
  });

  it('goes on by itself when the person does what an interactive step asks', () => {
    const element = document.createElement('button');
    element.id = 'generate';
    document.body.append(element);
    const vm = viewModel({ target: 'generate', action: 'click', yourTurn: 'Click it' });
    render(<TutorialView viewModel={vm} />);
    element.click();
    expect(vm.onNext).toHaveBeenCalledOnce();
  });

  it('veils the whole page lightly and centres the panel for a step about the whole screen', () => {
    const { container } = render(<TutorialView viewModel={viewModel()} />);
    expect(container.querySelector('.tutorial-halo')).toBeNull();
    expect([...container.querySelectorAll('.tutorial-blur')].map(pane => pane.className)).toEqual(['tutorial-blur whole']);
    expect(screen.getByRole('dialog').className).toBe('tutorial');
  });

  it('asks the person to act, and lets them skip it', () => {
    const vm = viewModel({ action: 'click', yourTurn: 'Your turn: click it', primary: '[ui.tutorial.skip]' });
    render(<TutorialView viewModel={vm} />);
    expect(screen.getByText('Your turn: click it')).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: '[ui.tutorial.skip]' }));
    expect(vm.onPrimary).toHaveBeenCalledOnce();
  });

  it('says why the step cannot be shown, and opens its screen when another one is shown', () => {
    const vm = viewModel({ hint: 'Open Generate', elsewhere: true });
    render(<TutorialView viewModel={vm} />);
    expect(screen.getByText(/Open Generate/)).toBeTruthy();
    fireEvent.click(screen.getByRole('button', { name: '[ui.tutorial.show]' }));
    expect(vm.onShow).toHaveBeenCalledOnce();
  });

  it('goes to the previous and the next step, never back from the first one', () => {
    const vm = viewModel();
    render(<TutorialView viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.tutorial.next]' }));
    fireEvent.click(screen.getByRole('button', { name: '[ui.tutorial.previous]' }));
    expect(vm.onPrimary).toHaveBeenCalledOnce();
    expect(vm.onPrevious).toHaveBeenCalledOnce();
    cleanup();
    render(<TutorialView viewModel={viewModel({ first: true })} />);
    expect((screen.getByRole('button', { name: '[ui.tutorial.previous]' }) as HTMLButtonElement).disabled).toBe(true);
  });

  it('closes on the close button and on Escape', () => {
    const vm = viewModel();
    render(<TutorialView viewModel={vm} />);
    fireEvent.click(screen.getByRole('button', { name: '[ui.tutorial.close]' }));
    fireEvent.keyDown(document, { key: 'Escape' });
    expect(vm.onClose).toHaveBeenCalledTimes(2);
  });
});

describe('panelPlace', () => {
  it('centres the panel when the step points at no element', () => {
    expect(panelPlace(undefined, 1440, 900)).toBeUndefined();
  });

  it('puts the panel to the right of the element when there is room, else to its left', () => {
    expect(panelPlace({ top: 200, left: 40, width: 600, height: 80 }, 1440, 900)).toEqual({ top: '200px', bottom: 'auto', left: '664px', right: 'auto', maxHeight: '676px' });
    expect(panelPlace({ top: 200, left: 800, width: 600, height: 80 }, 1440, 900)?.left).toBe('216px');
  });

  it('keeps the panel tall enough beside an element low in the page', () => {
    expect(panelPlace({ top: 800, left: 40, width: 600, height: 40 }, 1440, 900)?.top).toBe('416px');
  });

  it('puts the panel under or above a wide element, wherever the text fits and there is more room', () => {
    expect(panelPlace({ top: 100, left: 40, width: 1300, height: 200 }, 1440, 1000)).toEqual({ top: '324px', bottom: 'auto', left: '40px', right: 'auto', maxHeight: '652px' });
    expect(panelPlace({ top: 700, left: 40, width: 1300, height: 200 }, 1440, 1000)).toEqual({ top: 'auto', bottom: '324px', left: '40px', right: 'auto', maxHeight: '652px' });
  });

  it('puts the panel in a bottom corner, at full height, away from the element framed in a block that fills the screen', () => {
    const block = { top: 300, left: 300, width: 1040, height: 560 };
    expect(panelPlace(block, 1650, 866)).toEqual({ top: 'auto', bottom: '24px', left: 'auto', right: '24px', maxHeight: '818px' });
    expect(panelPlace(block, 1650, 866, { top: 400, left: 1100, width: 200, height: 40 })).toEqual({ top: 'auto', bottom: '24px', left: '24px', right: 'auto', maxHeight: '818px' });
  });
});
