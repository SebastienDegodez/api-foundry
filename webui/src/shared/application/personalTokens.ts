import type { IssuedTokens, PersonalToken, TokenPermission } from '../kernel/foundry';
import type { Label } from '../kernel/labels';
import { dayAndTime } from '../kernel/written';
// The personal tokens as « Mes jetons », the rights of a team space and the Administration write them (A6.1, A6.4). Whether a token
// is over, who may revoke it and how long it stays listed are Foundry's rules: the pages show its answers.

// From the least to the most that a token allows: each includes the one before.
export const TOKEN_PERMISSIONS: TokenPermission[] = ['reading', 'generation', 'proposal', 'administration'];

// What an instance allows until an administrator decides: the administration of a space is discouraged, and never there by itself.
export const USUAL_PERMISSIONS: TokenPermission[] = TOKEN_PERMISSIONS.filter(permission => permission !== 'administration');

// « Lecture, Génération ».
export const permissionsText = (label: Label, permissions: TokenPermission[]): string =>
  permissions.map(permission => label(`ui.tokens.permission.${permission}`)).join(', ');

export type TokenRow = {
  id: string;
  name: string;
  // Whose it is; empty on the page of the person themselves.
  person: string;
  space: string;
  permission: string;
  lastDay: string;
  lastUse: string;
  // « Révoqué par Nadia le 2027-01-15 »; null while nobody revoked it.
  revoked: string | null;
  // « Révoquer « poste de Karim », espace checkout »; null for a token that serves no more.
  revoke: string | null;
};

const row = (label: Label, token: PersonalToken, person: string, space: string, revoke: string): TokenRow => ({
  id: token.id,
  name: token.name,
  person,
  space,
  permission: label(`ui.tokens.permission.${token.permission}`),
  lastDay: lastDay(label, token),
  lastUse: label(...lastUse(token)),
  revoked: token.revoked && label('ui.tokens.revokedBy', token.revoked.person, dayAndTime(token.revoked.at)?.[0]),
  revoke: token.revoked || token.expired ? null : revoke
});

// A token that is over no longer sleeps: Foundry says one or the other.
function lastDay(label: Label, { expiresOn, expired, asleep }: PersonalToken): string {
  if (expired) {
    return label('ui.tokens.expired', expiresOn);
  }
  return asleep ? label('ui.tokens.asleep', expiresOn) : expiresOn;
}

// Up to an hour late: the pages say it beside the list. None kept does not say that the token never served; unknown says that what was
// kept cannot be read.
function lastUse({ lastUsedAt, lastUseUnknown }: PersonalToken): [string, ...string[]] {
  if (lastUseUnknown) {
    return ['ui.tokens.lastUse.unknown'];
  }
  const used = dayAndTime(lastUsedAt);
  return used ? ['ui.tokens.lastUse.at', ...used] : ['ui.tokens.lastUse.none'];
}

// A name may be given twice in one space: the last day then tells which token a button and its window revoke.
function toldApart(label: Label, rows: TokenRow[]): TokenRow[] {
  const asked = rows.map(({ revoke }) => revoke);
  return rows.map(one => (one.revoke !== null && asked.indexOf(one.revoke) !== asked.lastIndexOf(one.revoke)
    ? { ...one, revoke: label('ui.tokens.revoke.titleUntil', one.revoke, one.lastDay) } : one));
}

// The tokens of the person who reads them; « spaceOf » writes a team space.
export const ownTokenRows = (label: Label, tokens: PersonalToken[], spaceOf: (space: string) => string): TokenRow[] =>
  toldApart(label, tokens.map(token => row(label, token, '', spaceOf(token.space), label('ui.tokens.revoke.title', token.name, spaceOf(token.space)))));

// The tokens an administrator looks after.
export const issuedTokenRows = (label: Label, { tokens }: IssuedTokens): TokenRow[] =>
  toldApart(label, tokens.map(({ person, token }) => row(label, token, person, token.space, label('ui.tokens.revoke.titleOf', token.name, person, token.space))));

// The reasons why a zone of tokens is not for the person: the page then leaves it out, and shows any other refusal in it.
const NOT_THEIRS = new Set(['NotAnAdministrator', 'MembersManagementMissing', 'NotATeamSpaceMember', 'NotAnInternalUser']);

export const isNotTheirs = (reason: string | undefined): boolean => NOT_THEIRS.has(reason ?? '');
