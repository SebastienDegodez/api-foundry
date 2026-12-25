import type { ApiRights, GivenApiRight, RoleHolder, SpaceRole, SpaceRoles, TeamSpaces } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import type { RightsGateway } from './RightsGateway';
import { dayAndTime } from '../../shared/kernel/written';
// The « Droits » screen (A2.2, A2.3) as pure functions: who has a role in a team space, given by whom, and what each role
// allows. Which role wins and who may decide are Foundry's rules: the screen only shows its answers.

// From the least to the most that a role allows.
export const ROLES: SpaceRole[] = ['reader', 'contributor', 'administrator'];

// The space shown: the one chosen, else the one the person works in, else the first.
export function shownSpace(spaces: string[], chosen: string, working: string): string {
  return [chosen, working].find(space => spaces.includes(space)) ?? spaces[0] ?? '';
}

// What the person sees once a role is decided. They may have changed their own: Foundry answers a decision with the rights the
// request began with, so what they may still do is asked again. `left` when they have left the space: those that remain.
// The decision is made: when Foundry does not answer this, its roles are shown all the same.
export async function afterDecision(api: Pick<RightsGateway, 'teamSpaces' | 'spaceRoles'>, space: string, roles: SpaceRoles): Promise<{ left: TeamSpaces | null; roles: SpaceRoles }> {
  try {
    const left = await api.teamSpaces();
    if (!left.spaces.includes(space)) {
      return { left, roles };
    }
    const { manageable } = await api.spaceRoles(space);
    return { left: null, roles: { ...roles, manageable } };
  } catch {
    return { left: null, roles };
  }
}

// A person as soon as an « @ » is typed, a group otherwise: a mistyped address is refused by Foundry, never kept as a group.
export function typedHolder(text: string): RoleHolder {
  const name = text.trim();
  return { kind: name.includes('@') ? 'person' : 'group', name };
}

export type HolderRow = { key: string; holder: RoleHolder; kind: string; role: SpaceRole; givenBy: string; team: boolean; exceptions: string[] };

export const keyOf = ({ kind, name }: RoleHolder) => `${kind} ${name}`;

// Each group and person with a role: who gave it is the latest decision about them, the team has its own before any; and what they were given on single APIs.
export function holderRows(label: Label, { space, roles, decisions }: SpaceRoles, given: GivenApiRight[]): HolderRow[] {
  return roles.map(({ kind, name, role }) => {
    const latest = decisions.find(decision => keyOf(decision) === keyOf({ kind, name }));
    return {
      key: keyOf({ kind, name }),
      holder: { kind, name },
      kind: label(`ui.rights.kind.${kind}`),
      role,
      givenBy: latest ? traceText(label, latest) : label('ui.rights.atTheStart'),
      team: kind === 'group' && name === space,
      exceptions: given.filter(one => keyOf(one) === keyOf({ kind, name })).map(one => label('ui.rights.exception', one.api, label(`ui.rights.right.${one.right}`)))
    };
  });
}

export type JournalLine = { key: string; what: string; trace: string };

// « karim@acme.example : aucun → Lecteur », « karim@acme.example, acme-payments : aucun → Gérer », « Thomas, 2026-12-23 »: the
// decisions on the roles and those on single APIs, the most recent first, each kind in the order Foundry answers it.
export function journalLines(label: Label, { decisions }: SpaceRoles, onApis: ApiRights['decisions']): JournalLine[] {
  const text = (kind: 'role' | 'right', held: string | null) => label(held ? `ui.rights.${kind}.${held}` : 'ui.rights.noRole');
  const roles = decisions.map((decision, index) => ({
    at: decision.at,
    key: `role ${decisions.length - index}`,
    what: label('ui.rights.journal.line', decision.name, text('role', decision.from), text('role', decision.to)),
    trace: traceText(label, decision)
  }));
  const rights = onApis.map((decision, index) => ({
    at: decision.at,
    key: `right ${onApis.length - index}`,
    what: label('ui.rights.journal.line', label('ui.rights.journal.onApi', decision.name, decision.api), text('right', decision.from), text('right', decision.to)),
    trace: traceText(label, decision)
  }));
  return mostRecentFirst(roles, rights).map(({ key, what, trace }) => ({ key, what, trace }));
}

// Two lists already in that order, made one.
function mostRecentFirst<T extends { at: string }>(first: T[], second: T[]): T[] {
  const [one, other] = [first[0], second[0]];
  if (!one || !other) {
    return [...first, ...second];
  }
  return Date.parse(other.at) > Date.parse(one.at)
    ? [other, ...mostRecentFirst(first, second.slice(1))]
    : [one, ...mostRecentFirst(first.slice(1), second)];
}

export function traceText(label: Label, { person, at }: { person: string; at: string }): string {
  return label('ui.rights.givenBy', person, dayAndTime(at)?.[0] ?? at);
}

// What each role allows today, the least first: the first role that may do it, then every stronger one.
const PERMISSIONS: { key: string; from: SpaceRole }[] = [
  { key: 'see', from: 'reader' },
  { key: 'work', from: 'contributor' },
  { key: 'traffic', from: 'contributor' },
  { key: 'context', from: 'contributor' },
  { key: 'share', from: 'contributor' },
  { key: 'settings', from: 'administrator' },
  { key: 'manage', from: 'administrator' },
  { key: 'partners', from: 'administrator' },
  { key: 'members', from: 'administrator' }
];

export type PermissionRow = { key: string; action: string; allowed: { role: SpaceRole; yes: boolean; text: string }[] };

export function permissionRows(label: Label): PermissionRow[] {
  return PERMISSIONS.map(({ key, from }) => ({
    key,
    action: label(`ui.rights.permission.${key}`),
    allowed: ROLES.map(role => {
      const yes = ROLES.indexOf(role) >= ROLES.indexOf(from);
      return { role, yes, text: label(yes ? 'ui.rights.yes' : 'ui.rights.no') };
    })
  }));
}
