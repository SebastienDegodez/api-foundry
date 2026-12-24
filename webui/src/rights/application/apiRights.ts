import type { ApiRight, ApiRights, ExplainedApiRights, GivenApiRight, RoleHolder } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { keyOf, traceText } from './rights';
// « Droits sur une API » (A2.2) as pure functions: who has a right on one API of the space, why, and the exceptions that no
// longer count. What a right is worth is Foundry's rule: the screen only shows its answers.

// What an exception may give, the least first: reading is what every role gives already.
export const GIVEN_RIGHTS: ApiRight[] = ['modify', 'manage'];

// The API shown: the one chosen when the space owns it, else its first.
export function shownApi(apis: string[], chosen: string): string {
  return apis.includes(chosen) ? chosen : apis[0] ?? '';
}

export type ApiRightRow = {
  key: string;
  holder: RoleHolder;
  role: string;
  // Someone without a role enters the space only through one of their groups.
  withoutRole: boolean;
  right: string;
  exceptional: boolean;
  why: string;
  // Something was given on this API, be it no more than the role: it can be withdrawn.
  given: boolean;
};

// Each group and person with a right on the API: the exception is written with who gave it and when, the role otherwise.
export function apiRightRows(label: Label, { api, rights }: ExplainedApiRights, given: GivenApiRight[]): ApiRightRow[] {
  return rights.map(({ kind, name, role, right, given: exception }) => ({
    key: keyOf({ kind, name }),
    holder: { kind, name },
    role: label(role ? `ui.rights.role.${role}` : 'ui.rights.noRole'),
    withoutRole: role === null,
    right: label(`ui.rights.right.${right}`),
    exceptional: exception !== null,
    why: exception ? label('ui.rights.why.exception', traceText(label, exception)) : label('ui.rights.why.role'),
    given: given.some(one => one.api === api && keyOf(one) === keyOf({ kind, name }))
  }));
}

export type LostRight = { key: string; holder: RoleHolder; api: string; what: string };

// The exceptions on an API that left the space: they give nothing any more, and are still to withdraw.
export function lostRights(label: Label, { apis, given }: ApiRights): LostRight[] {
  return given.filter(one => !apis.includes(one.api)).map(({ kind, name, api, right }) => ({
    key: `${api} ${keyOf({ kind, name })}`,
    holder: { kind, name },
    api,
    what: label('ui.rights.lost.line', name, label('ui.rights.exception', api, label(`ui.rights.right.${right}`)))
  }));
}
