import type { RoleDecision, RoleHolder, SpaceRole, SpaceRoles } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
// The « Droits » screen (A2.2, A2.3) as pure functions: who has a role in a team space, given by whom, and what each role
// allows. Which role wins and who may decide are Foundry's rules: the screen only shows its answers.

// From the least to the most that a role allows.
export const ROLES: SpaceRole[] = ['reader', 'contributor', 'administrator'];

// The space shown: the one chosen, else the one the person works in, else the first.
export function shownSpace(spaces: string[], chosen: string, working: string): string {
  return [chosen, working].find(space => spaces.includes(space)) ?? spaces[0] ?? '';
}

// A person as soon as an « @ » is typed, a group otherwise: a mistyped address is refused by Foundry, never kept as a group.
export function typedHolder(text: string): RoleHolder {
  const name = text.trim();
  return { kind: name.includes('@') ? 'person' : 'group', name };
}

export type HolderRow = { key: string; holder: RoleHolder; kind: string; role: SpaceRole; givenBy: string; team: boolean };

const keyOf = ({ kind, name }: RoleHolder) => `${kind} ${name}`;

// Each group and person with a role: who gave it is the latest decision about them; the team has its own before any.
export function holderRows(label: Label, { space, roles, decisions }: SpaceRoles): HolderRow[] {
  return roles.map(({ kind, name, role }) => {
    const latest = decisions.find(decision => keyOf(decision) === keyOf({ kind, name }));
    return {
      key: keyOf({ kind, name }),
      holder: { kind, name },
      kind: label(`ui.rights.kind.${kind}`),
      role,
      givenBy: latest ? traceText(label, latest) : label('ui.rights.atTheStart'),
      team: kind === 'group' && name === space
    };
  });
}

export type JournalLine = { key: string; what: string; trace: string };

// « karim@acme.example : aucun → Lecteur », « Thomas, 2026-12-23 », the most recent first, as Foundry answers them.
export function journalLines(label: Label, { decisions }: SpaceRoles): JournalLine[] {
  const text = (role: SpaceRole | null) => label(role ? `ui.rights.role.${role}` : 'ui.rights.noRole');
  return decisions.map((decision, index) => ({
    key: String(decisions.length - index),
    what: label('ui.rights.journal.line', decision.name, text(decision.from), text(decision.to)),
    trace: traceText(label, decision)
  }));
}

function traceText(label: Label, { person, at }: RoleDecision): string {
  return label('ui.rights.givenBy', person, dayAndTime(at)?.[0] ?? at);
}

// What each role allows today, the least first: the first role that may do it, then every stronger one.
const PERMISSIONS: { key: string; from: SpaceRole }[] = [
  { key: 'see', from: 'reader' },
  { key: 'work', from: 'contributor' },
  { key: 'context', from: 'contributor' },
  { key: 'share', from: 'contributor' },
  { key: 'manage', from: 'administrator' }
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
