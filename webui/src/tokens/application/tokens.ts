import type { PersonalTokens, TokenPermission, TokenPolicy } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { SpaceChoice } from '../../shared/kernel/spaces';
import { dayAndTime } from '../../shared/kernel/written';
// The page « Mes jetons » (A6.1, A6.3) as pure functions. What a token allows, how long it may last and whether it is over are
// Foundry's rules: the page only offers choices and shows its answers. How a token is written: shared/application/personalTokens.

const DURATIONS = [7, 30, 60];
const USUAL_DURATION = 30;
// A token that administers a space is short: Foundry refuses more, and the page offers the week first.
const LONGEST_ADMINISTRATION = 30;
const USUAL_ADMINISTRATION = 7;

// A team space where the person has a role, and whether they administer it.
export type TokenSpace = SpaceChoice & { administered: boolean };

// The permissions offered for a space: its administration only to who administers it.
export const permissionsFor = ({ permissions }: Pick<TokenPolicy, 'permissions'>, space: TokenSpace | undefined): TokenPermission[] =>
  permissions.filter(permission => permission !== 'administration' || space?.administered === true);

// The most days a token with this permission may last.
export const longestFor = (permission: TokenPermission, { longestDays }: Pick<TokenPolicy, 'longestDays'>): number =>
  permission === 'administration' ? Math.min(longestDays, LONGEST_ADMINISTRATION) : longestDays;

// The durations offered, in days, up to the longest the instance allows (A6.2).
export const durationsUpTo = (longest: number): number[] => [...DURATIONS.filter(days => days < longest), longest];

// The days of a new token: those chosen while the instance still allows them, else the usual ones, else the longest.
export const tokenDays = (chosen: number | null, longest: number, permission: TokenPermission): number =>
  chosen !== null && durationsUpTo(longest).includes(chosen) ? chosen : Math.min(permission === 'administration' ? USUAL_ADMINISTRATION : USUAL_DURATION, longest);

// When the groups the tokens rely on were last read; null before the first token.
export function groupsReadText(label: Label, { groupsReadAt }: Pick<PersonalTokens, 'groupsReadAt'>): string | null {
  const read = dayAndTime(groupsReadAt);
  return read && label('ui.tokens.groupsReadAt', ...read);
}

// The space a new token is for: the one chosen while the person is still in it, else the one they work in, else the first.
export function tokenSpace(spaces: SpaceChoice[], chosen: string, working: string | undefined): string {
  return [chosen, working].find(space => spaces.some(({ id }) => id === space)) ?? spaces[0]?.id ?? '';
}
