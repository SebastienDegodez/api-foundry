import { useCallback, useState } from 'react';
import { journeys, pageTour } from '../../application/tutorial';
import { labelOf, type Labels } from '../../../shared/kernel/labels';

export type TutorialLauncherViewModelInput = {
  labels: Labels;
  // The screen shown: its own tour comes first.
  screen: string;
  standalone: boolean;
  // The screens that cannot open for this person: a journey that crosses one is not offered. None when left out.
  closed?: Record<string, boolean>;
  onStart: (tourId: string) => void;
};

export type TutorialChoice = { id: string; title: string; summary: string; steps: string };

export type TutorialLauncherViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  open: boolean;
  page: TutorialChoice | null;
  journeys: TutorialChoice[];
  onToggle: () => void;
  onDismiss: () => void;
  onChoose: (id: string) => void;
};

// The tutorial button and its menu: the tour of the page open, then the main journeys; the person chooses.
export const useTutorialLauncherViewModel = ({ labels, screen, standalone, closed, onStart }: TutorialLauncherViewModelInput): TutorialLauncherViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [open, setOpen] = useState(false);
  const page = pageTour(screen);
  const choice = (tour: { id: string; title: string; summary: string; steps: unknown[] }): TutorialChoice => ({
    id: tour.id, title: label(tour.title), summary: label(tour.summary), steps: label('ui.tutorial.steps', tour.steps.length)
  });
  return {
    label,
    open,
    page: page ? choice(page) : null,
    journeys: journeys(standalone).filter(({ steps }) => !steps.some(step => closed?.[step.screen])).map(choice),
    onToggle: () => setOpen(was => !was),
    onDismiss: () => setOpen(false),
    onChoose: id => {
      setOpen(false);
      onStart(id);
    }
  };
};
