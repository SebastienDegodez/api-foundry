import type { IssuedTokens, PersonalToken } from '../kernel/foundry';
import type { Label } from '../kernel/labels';
import { dayAndTime } from '../kernel/written';
// The personal tokens as « Mes jetons », the rights of a team space and the Administration write them (A6.1, A6.4). Whether a token
// is over, who may revoke it and how long it stays listed are Foundry's rules: the pages show its answers.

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
  // « Révoquer « poste de Karim » »; null for a token that serves no more.
  revoke: string | null;
};

const row = (label: Label, token: PersonalToken, person: string, space: string, revoke: string): TokenRow => ({
  id: token.id,
  name: token.name,
  person,
  space,
  permission: label(`ui.tokens.permission.${token.permission}`),
  lastDay: token.expired ? label('ui.tokens.expired', token.expiresOn) : token.expiresOn,
  lastUse: label(...lastUse(token)),
  revoked: token.revoked && label('ui.tokens.revokedBy', token.revoked.person, dayAndTime(token.revoked.at)?.[0]),
  revoke: token.revoked || token.expired ? null : revoke
});

// Up to an hour late: the pages say it beside the list. None kept does not say that the token never served.
function lastUse({ lastUsedAt }: PersonalToken): [string, ...string[]] {
  const used = dayAndTime(lastUsedAt);
  return used ? ['ui.tokens.lastUse.at', ...used] : ['ui.tokens.lastUse.none'];
}

// The tokens of the person who reads them; « spaceOf » writes a team space.
export const ownTokenRows = (label: Label, tokens: PersonalToken[], spaceOf: (space: string) => string): TokenRow[] =>
  tokens.map(token => row(label, token, '', spaceOf(token.space), label('ui.tokens.revoke.title', token.name)));

// The tokens an administrator looks after.
export const issuedTokenRows = (label: Label, { tokens }: IssuedTokens): TokenRow[] =>
  tokens.map(({ person, token }) => row(label, token, person, token.space, label('ui.tokens.revoke.titleOf', token.name, person)));

// The reasons why a zone of tokens is not for the person: the page then leaves it out, and shows any other refusal in it.
const NOT_THEIRS = ['NotAnAdministrator', 'MembersManagementMissing', 'NotATeamSpaceMember', 'NotAnInternalUser'];

export const isNotTheirs = (reason: string | undefined): boolean => NOT_THEIRS.includes(reason ?? '');
