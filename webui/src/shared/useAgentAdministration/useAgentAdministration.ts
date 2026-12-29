// What a person chooses to have an agent administer (A6.8), on the page that connects it and on « Mes agents ». Nothing is chosen in advance, and a
// choice made for one space is dropped with it.
import { useState } from 'react';
import { ADMINISTRATION_DAYS, administrationGiven, chargesOf, USUAL_DAYS, type Charge, type ChosenAdministration } from '../kernel/agentAdministration';
import type { AdministrationGiven, AgentSpace } from '../kernel/foundry';
import type { Label } from '../kernel/labels';

export type AdministrationForm = {
  label: Label;
  charges: { key: Charge; text: string; hint: string; chosen: boolean; choose: () => void }[];
  // The choice of nothing, where the person may still say so.
  nothing: { text: string; chosen: boolean; choose: () => void };
  api: string;
  apis: string[];
  chooseApi: (api: string) => void;
  days: number;
  durations: { value: number; text: string }[];
  chooseDays: (days: number) => void;
};

export type AgentAdministrationChoice = {
  // Null where the person administers nothing: there is nothing to give.
  form: AdministrationForm | null;
  given: AdministrationGiven | null;
  // Drops the choice: one made for an agent is nothing for the next one.
  forget: () => void;
};

export function useAgentAdministration(label: Label, space: AgentSpace | undefined): AgentAdministrationChoice {
  const nothing: ChosenAdministration = { space: space?.id ?? '', charge: null, api: null, days: USUAL_DAYS };
  const [asked, setAsked] = useState<ChosenAdministration | null>(null);
  const chosen = asked?.space === nothing.space ? asked : nothing;
  const charges = chargesOf(space);
  const choose = (change: Partial<ChosenAdministration>) => setAsked({ ...chosen, ...change });
  return {
    form: space && charges.length > 0 ? {
      label,
      charges: charges.map(key => ({
        key, text: label(`ui.agentAdministration.${key}`), hint: label(`ui.agentAdministration.${key}.hint`), chosen: chosen.charge === key, choose: () => choose({ charge: key })
      })),
      nothing: { text: label('ui.agentAdministration.nothing'), chosen: chosen.charge === null, choose: () => choose({ charge: null }) },
      api: chosen.api ?? space.managedApis[0] ?? '',
      apis: space.managedApis,
      chooseApi: api => choose({ api }),
      days: chosen.days,
      durations: ADMINISTRATION_DAYS.map(value => ({ value, text: value === 1 ? label('ui.agentAdministration.day') : label('ui.agentAdministration.days', value) })),
      chooseDays: days => choose({ days })
    } : null,
    given: administrationGiven(chosen, space),
    forget: () => setAsked(null)
  };
}
