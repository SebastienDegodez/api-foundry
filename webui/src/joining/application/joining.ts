import type { JoinableSpaces, JoinStanding } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { spaceText } from '../../shared/kernel/spaces';
// The page « Rejoindre un espace » (A2.10) as pure functions. Which spaces may be asked for, and how often, are Foundry's rules:
// the page only shows its answers.

export type JoinableRow = {
  space: string;
  text: string;
  standing: JoinStanding | null;
  // « Demande en attente », « Demande refusée », « Demande close : espace archivé »; none before a first request.
  standingText: string | null;
  // The request to take back, the only thing to do while it waits; null when one may be made.
  waiting: string | null;
  // Null for a request closed with its space, which is archived: there is nothing to do.
  action: string | null;
  // The same with the name of the space: what the button is called among the others.
  actionName: string | null;
};

export function joinableRows(label: Label, { spaces }: JoinableSpaces): JoinableRow[] {
  return spaces.map(({ space, displayName, request }) => {
    const text = spaceText(space, displayName);
    const standing = request?.standing ?? null;
    const action = standing === 'closed' ? null : `ui.join.${ACTIONS[standing ?? 'none']}`;
    return {
      space,
      text,
      standing,
      standingText: standing && label(`ui.join.${standing}`),
      waiting: request?.standing === 'waiting' ? request.id : null,
      action: action && label(action),
      actionName: action && label(`${action}For`, text)
    };
  });
}

const ACTIONS = { none: 'ask', refused: 'again', waiting: 'withdraw' };

const waitingIds = ({ spaces }: JoinableSpaces) => spaces.flatMap(({ request }) => request?.standing === 'waiting' ? [request.id] : []);

// Whether one of the requests that waited no longer does: refused, or accepted, which takes its space out of the list.
export function answeredSince(before: JoinableSpaces, now: JoinableSpaces): boolean {
  const waiting = new Set(waitingIds(now));
  return waitingIds(before).some(id => !waiting.has(id));
}

export const someWaiting = (read: JoinableSpaces): boolean => waitingIds(read).length > 0;
