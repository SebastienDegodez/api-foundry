import type { JoinRequest, SpaceRole } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { spaceText } from '../../shared/kernel/spaces';
import { dayAndTime } from '../../shared/kernel/written';
// The requests to join a team space (A2.11) as an administrator reads them, as a pure function. Which ones they may answer is Foundry's rule.

export type JoinRequestRow = {
  id: string;
  person: string;
  address: string;
  space: string;
  // Said of a space nobody administers: an administrator of the instance answers for it.
  alone: string | null;
  asked: string;
  role: SpaceRole;
  roleLabel: string;
  acceptLabel: string;
  refuseLabel: string;
};

// Each request with the role chosen for it, else the one Foundry proposes.
export function joinRequestRows(label: Label, requests: JoinRequest[], chosen: Record<string, SpaceRole>): JoinRequestRow[] {
  return requests.map(({ id, space: identifier, displayName, person, address, at, proposedRole, withoutAdministrator }) => {
    const space = spaceText(identifier, displayName);
    return {
      id,
      person,
      address,
      space,
      alone: withoutAdministrator ? label('ui.rights.requests.withoutAdministrator') : null,
      asked: dayAndTime(at)?.[0] ?? at,
      role: chosen[id] ?? proposedRole,
      roleLabel: label('ui.rights.requests.roleOf', address, space),
      acceptLabel: label('ui.rights.requests.acceptFor', address, space),
      refuseLabel: label('ui.rights.requests.refuseFor', address, space)
    };
  });
}
