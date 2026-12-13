import type { TutorialChoice as Choice } from '../useTutorialLauncherViewModel/useTutorialLauncherViewModel';

export type TutorialChoiceProps = { choice: Choice; onChoose: (id: string) => void };

// One tour of the tutorial menu: its title, what it shows and how many steps it takes.
export const TutorialChoice = ({ choice, onChoose }: TutorialChoiceProps) => (
  <li>
    <button type="button" className="choice" onClick={() => onChoose(choice.id)}>
      <strong>{choice.title}</strong>
      <span className="summary">{choice.summary}</span>
      <span className="steps">{choice.steps}</span>
    </button>
  </li>
);
