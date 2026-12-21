import { renderHook } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { tourOf, type Tour } from '../../application/tutorial';
import { useTutorialViewModel, type TutorialViewModelInput } from './useTutorialViewModel';

const labels = {
  'ui.tutorial.journey.deliver.title': 'Deliver examples', 'ui.tutorial.step.generate.contract.title': 'The contract',
  'ui.tutorial.step.generate.contract.text': 'Everything starts from a contract: pick Order API 1.3.',
  'ui.tutorial.position': 'Step {0} of {1}', 'ui.tutorial.needsProposal': 'Generate first', 'ui.tutorial.elsewhere': 'Open {0}',
  'ui.tutorial.yourTurn.change': 'Choose in the field', 'ui.tutorial.yourTurn.click': 'Click it', 'ui.tab.generate': 'Generate',
  'ui.tab.catalogue': 'Catalogue', 'ui.tutorial.inside.api': 'Open an API of the catalogue'
};
const deliver = tourOf('deliver', true) as Tour;
const indexOf = (screen: string, key: string) => deliver.steps.findIndex(step => step.screen === screen && step.key === key);
const input = (over: Partial<TutorialViewModelInput> = {}): TutorialViewModelInput => ({
  labels, tour: deliver, index: 0, screen: 'generate', hasProposal: false, onStep: vi.fn(), onClose: vi.fn(), ...over
});

describe('useTutorialViewModel', () => {
  it('explains the step as to a newcomer, and points at its element', () => {
    const { result } = renderHook(() => useTutorialViewModel(input()));
    expect(result.current).toMatchObject({
      tourTitle: 'Deliver examples', title: 'The contract', target: 'step-contract', position: `Step 1 of ${deliver.steps.length}`,
      text: 'Everything starts from a contract: pick Order API 1.3.', first: true, last: false, hint: null, action: null, yourTurn: null
    });
  });

  it('asks the person to choose in a field, or to click, on an interactive step', () => {
    const change = renderHook(() => useTutorialViewModel(input({ index: indexOf('generate', 'api') }))).result.current;
    expect(change).toMatchObject({ target: 'microcks-api', action: 'change', yourTurn: 'Choose in the field', primary: 'ui.tutorial.skip' });
    const click = renderHook(() => useTutorialViewModel(input({ index: indexOf('generate', 'run') }))).result.current;
    expect(click).toMatchObject({ target: 'generate', action: 'click', yourTurn: 'Click it' });
  });

  it('waits for a proposal before a step of the Review, pointing at nothing and asking nothing', () => {
    const { result } = renderHook(() => useTutorialViewModel(input({ index: indexOf('review', 'items') })));
    expect(result.current).toMatchObject({ hint: 'Generate first', target: null, action: null, elsewhere: false });
  });

  it('offers to open the screen of the step when another one is shown', () => {
    const onStep = vi.fn();
    const { result } = renderHook(() => useTutorialViewModel(input({ screen: 'audit', onStep, index: indexOf('generate', 'run') })));
    expect(result.current).toMatchObject({ hint: 'Open Generate', target: null, action: null, elsewhere: true });
    result.current.onShow();
    expect(onStep).toHaveBeenCalledWith(indexOf('generate', 'run'));
  });

  it('asks to open an API on the catalogue for a step of the page of an API, its cards left usable, without offering to show it', () => {
    const portal = tourOf('portal', true) as Tour;
    const at = portal.steps.findIndex(step => step.screen === 'api' && step.key === 'impact');
    const { result } = renderHook(() => useTutorialViewModel(input({ tour: portal, index: at, screen: 'catalogue' })));
    expect(result.current).toMatchObject({ hint: 'Open an API of the catalogue', target: 'catalogue-apis', action: null, reveal: null, elsewhere: false });
  });

  it('offers to open the catalogue for a step of the page of an API from another screen', () => {
    const portal = tourOf('portal', true) as Tour;
    const at = portal.steps.findIndex(step => step.screen === 'api');
    const { result } = renderHook(() => useTutorialViewModel(input({ tour: portal, index: at, screen: 'agents' })));
    expect(result.current).toMatchObject({ hint: 'Open Catalogue', elsewhere: true });
  });

  it('points at a zone of a tab of the page of an API, and names the tab to open when it is not shown', () => {
    const api = tourOf('page:api', true) as Tour;
    const at = api.steps.findIndex(step => step.key === 'impact');
    const { result } = renderHook(() => useTutorialViewModel(input({ tour: api, index: at, screen: 'api' })));
    expect(result.current).toMatchObject({ target: 'changes-impact-0', reveal: 'api-tab-changes', hint: null });
  });

  it('goes on with the main button, and finishes the tour on its last step', () => {
    const onStep = vi.fn();
    const onClose = vi.fn();
    const first = renderHook(() => useTutorialViewModel(input({ onStep, onClose }))).result.current;
    expect(first.primary).toBe('ui.tutorial.next');
    first.onPrimary();
    const last = renderHook(() => useTutorialViewModel(input({ onStep, onClose, index: deliver.steps.length - 1, hasProposal: true, screen: 'preview' }))).result.current;
    expect(last.primary).toBe('ui.tutorial.finish');
    last.onPrimary();
    expect(onStep).toHaveBeenCalledWith(1);
    expect(onClose).toHaveBeenCalledOnce();
  });

  it('moves one step, never outside the tour', () => {
    const onStep = vi.fn();
    renderHook(() => useTutorialViewModel(input({ onStep }))).result.current.onPrevious();
    renderHook(() => useTutorialViewModel(input({ onStep, index: 99 }))).result.current.onNext();
    expect(onStep.mock.calls).toEqual([[0], [deliver.steps.length - 1]]);
  });

  it('numbers every zone of a page tour, the current one marked, and goes straight to the one picked', () => {
    const onStep = vi.fn();
    const audit = tourOf('page:audit', true) as Tour;
    const { result } = renderHook(() => useTutorialViewModel(input({ tour: audit, index: 2, screen: 'audit', onStep })));
    expect(result.current.marks.map(mark => [mark.number, mark.target, mark.current])).toEqual([
      [2, 'audited-contracts', false], [3, 'findings-title', true], [4, 'fix-title', false], [5, 'correction-heading', false],
      [6, 'differences-heading', false], [7, 'compatibility-heading', false]]);
    result.current.onJump(5);
    expect(onStep).toHaveBeenCalledWith(5);
  });

  it('numbers no zone on a journey', () => {
    const { result } = renderHook(() => useTutorialViewModel(input()));
    expect(result.current.marks).toEqual([]);
  });
});
