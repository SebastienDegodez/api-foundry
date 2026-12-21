import { useCallback } from 'react';
import { clamped, entryOf, holderOf, reachable, type Act, type Tour, type TutorialStep } from '../../application/tutorial';
import { labelOf, type Labels } from '../../../shared/kernel/labels';

export type TutorialViewModelInput = {
  labels: Labels;
  tour: Tour;
  index: number;
  // The screen shown now (« api » while the page of an API is open), and whether a proposal is open (the Review and its Preview need one).
  screen: string;
  hasProposal: boolean;
  // Moves to a step; the page shows its screen when it can.
  onStep: (index: number) => void;
  onClose: () => void;
};

type Label = (key: string, ...parameters: unknown[]) => string;

// A zone of the page tour, numbered as its step, that the person may pick to go straight to it.
export type TutorialMark = { target: string; number: number; title: string; current: boolean; index: number };

export type TutorialViewModel = {
  label: Label;
  tourTitle: string;
  title: string;
  // What a newcomer to the team needs to hear about the zone.
  text: string;
  position: string;
  // The id of the element to show, null when the step is about the whole screen or its screen is not shown.
  target: string | null;
  // The control that opens the part of the screen holding the element, when it is not shown: a tab of the page of an API.
  reveal: string | null;
  // What the person does on an interactive step, null otherwise; and what the card asks them.
  action: Act | null;
  yourTurn: string | null;
  // What keeps the step from being shown: a proposal to create first, or another screen open.
  hint: string | null;
  elsewhere: boolean;
  // On the tour of a page, every zone of it numbered over the blur; none on a journey.
  marks: TutorialMark[];
  onJump: (index: number) => void;
  first: boolean;
  last: boolean;
  // The main button: finishes the last step, skips an interactive one, else goes on.
  primary: string;
  onPrimary: () => void;
  onPrevious: () => void;
  onNext: () => void;
  onShow: () => void;
  onClose: () => void;
};

// Where the step stands from the screen shown: there, inside a page this screen opens (the page of an API from the
// catalogue), or on another screen.
type Where = 'here' | 'inside' | 'elsewhere';

function whereOf(stepScreen: string, screen: string): Where {
  if (stepScreen === screen) {
    return 'here';
  }
  return holderOf(stepScreen) === screen ? 'inside' : 'elsewhere';
}

function hintOf(label: Label, waiting: boolean, where: Where, stepScreen: string): string | null {
  if (waiting) {
    return label('ui.tutorial.needsProposal');
  }
  if (where === 'inside') {
    return label(`ui.tutorial.inside.${stepScreen}`);
  }
  return where === 'elsewhere' ? label('ui.tutorial.elsewhere', label(`ui.tab.${holderOf(stepScreen)}`)) : null;
}

function targetOf(shown: boolean, inside: boolean, step: TutorialStep | undefined): string | null {
  if (!step) {
    return null;
  }
  if (shown) {
    return step.target;
  }
  return inside ? entryOf(step.screen) : null;
}

function primaryKey(last: boolean, action: Act | null): string {
  if (last) {
    return 'ui.tutorial.finish';
  }
  return action ? 'ui.tutorial.skip' : 'ui.tutorial.next';
}

export const useTutorialViewModel = ({ labels, tour, index, screen, hasProposal, onStep, onClose }: TutorialViewModelInput): TutorialViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const at = clamped(index, tour.steps.length);
  const step = tour.steps[at];
  const waiting = step ? !reachable(step, hasProposal) : false;
  const where = step ? whereOf(step.screen, screen) : 'here';
  const elsewhere = !waiting && where === 'elsewhere';
  const shown = !waiting && where === 'here';
  const action = shown ? step?.action ?? null : null;
  const last = at === tour.steps.length - 1;
  const onNext = () => onStep(clamped(at + 1, tour.steps.length));
  return {
    label,
    tourTitle: label(tour.title),
    title: label(step?.title ?? ''),
    text: label(step?.text ?? ''),
    position: label('ui.tutorial.position', at + 1, tour.steps.length),
    // Inside the screen that holds the page of the step, the place where the person opens it stays sharp and usable.
    target: targetOf(shown, !waiting && where === 'inside', step),
    reveal: shown ? step?.reveal ?? null : null,
    action,
    yourTurn: action ? label(`ui.tutorial.yourTurn.${action}`) : null,
    hint: hintOf(label, waiting, waiting ? 'here' : where, step?.screen ?? ''),
    elsewhere,
    marks: tour.kind === 'page' && shown ? tour.steps.flatMap((candidate, position) => (candidate.target ? [{
      target: candidate.target, number: position + 1, title: label(candidate.title), current: position === at, index: position
    }] : [])) : [],
    onJump: position => onStep(clamped(position, tour.steps.length)),
    first: at === 0,
    last,
    primary: label(primaryKey(last, action)),
    onPrimary: last ? onClose : onNext,
    onPrevious: () => onStep(clamped(at - 1, tour.steps.length)),
    onNext,
    onShow: () => onStep(at),
    onClose
  };
};
