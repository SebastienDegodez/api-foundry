import type { AdministrationGiven, AgentInService, AgentSpace } from './foundry';
import type { Label } from './labels';
// What a person gives an agent to administer (A6.8) as the pages choose and write it: nothing until they say so, one thing at a time, until a day.

export type Charge = AdministrationGiven['charge'];

export const ADMINISTRATION_DAYS = [1, 7, 14, 30];
export const USUAL_DAYS = 7;

// What the person administers in this space, and so may give.
export const chargesOf = (space: AgentSpace | undefined): Charge[] =>
  space ? [...(space.managedApis.length > 0 ? ['api' as const] : []), ...(space.managesRoles ? ['roles' as const] : [])] : [];

// Chosen for one space: it is nothing in another one.
export type ChosenAdministration = { space: string; charge: Charge | null; api: string | null; days: number };

// What the choice gives; null for nothing.
export function administrationGiven({ charge, api, days }: ChosenAdministration, space: AgentSpace | undefined): AdministrationGiven | null {
  if (charge === null || !chargesOf(space).includes(charge)) {
    return null;
  }
  return charge === 'roles' ? { charge, days } : { charge, api: api ?? space!.managedApis[0]!, days };
}

// « Gérer cart-api, jusqu'au 2027-01-19 »; null when it administers nothing.
export function administrationText(label: Label, { administration }: AgentInService['rights']): string | null {
  if (!administration) {
    return null;
  }
  const { api, lastDay } = administration;
  return api === null ? label('ui.agentAdministration.held.roles', lastDay) : label('ui.agentAdministration.held.api', api, lastDay);
}
