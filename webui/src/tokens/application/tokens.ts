import type { PersonalTokens, TokenPermission } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { SpaceChoice } from '../../shared/kernel/spaces';
import { dayAndTime } from '../../shared/kernel/written';
// The page « Mes jetons » (A6.1, A6.3) as pure functions. What a token allows, how long it may last and whether it is over are
// Foundry's rules: the page only offers choices and shows its answers.

// From the least to the most that a token allows: each includes the one before.
export const PERMISSIONS: TokenPermission[] = ['reading', 'generation', 'proposal'];

// The durations offered, in days, and the one chosen first.
export const DURATIONS = [7, 30, 60, 90];
export const USUAL_DURATION = 30;

export type TokenRow = { id: string; name: string; space: string; permission: string; lastDay: string };

// The tokens as the person reads them again: a space they are no longer in is written by its identifier.
export function tokenRows(label: Label, { tokens }: PersonalTokens, spaces: SpaceChoice[]): TokenRow[] {
  return tokens.map(({ id, name, space, permission, expiresOn, expired }) => ({
    id,
    name,
    space: spaces.find(choice => choice.id === space)?.text ?? space,
    permission: label(`ui.tokens.permission.${permission}`),
    lastDay: expired ? label('ui.tokens.expired', expiresOn) : expiresOn
  }));
}

// When the groups the tokens rely on were last read; null before the first token.
export function groupsReadText(label: Label, { groupsReadAt }: PersonalTokens): string | null {
  const read = dayAndTime(groupsReadAt);
  return read && label('ui.tokens.groupsReadAt', ...read);
}

// The space a new token is for: the one chosen while the person is still in it, else the one they work in, else the first.
export function tokenSpace(spaces: SpaceChoice[], chosen: string, working: string | undefined): string {
  return [chosen, working].find(space => spaces.some(({ id }) => id === space)) ?? spaces[0]?.id ?? '';
}
