import type { JoinableSpaces, JoinStanding } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { spaceText } from '../../shared/kernel/spaces';
// The page « Rejoindre un espace » (A2.10) as pure functions. Which spaces may be asked for, and how often, are Foundry's rules:
// the page only shows its answers.

export type JoinableRow = {
  space: string;
  text: string;
  standing: JoinStanding | null;
  // « Demande en attente », « Demande refusée »; none before a first request.
  standingText: string | null;
  // The request to take back, the only thing to do while it waits; null when one may be made.
  waiting: string | null;
  action: string;
  // The same with the name of the space: what the button is called among the others.
  actionName: string;
};

export function joinableRows(label: Label, { spaces }: JoinableSpaces): JoinableRow[] {
  return spaces.map(({ space, displayName, request }) => {
    const text = spaceText(space, displayName);
    const standing = request?.standing ?? null;
    const action = `ui.join.${ACTIONS[standing ?? 'none']}`;
    return {
      space,
      text,
      standing,
      standingText: standing && label(`ui.join.${standing}`),
      waiting: request?.standing === 'waiting' ? request.id : null,
      action: label(action),
      actionName: label(`${action}For`, text)
    };
  });
}

const ACTIONS = { none: 'ask', refused: 'again', waiting: 'withdraw' };

export const someWaiting = ({ spaces }: JoinableSpaces): boolean => spaces.some(({ request }) => request?.standing === 'waiting');
