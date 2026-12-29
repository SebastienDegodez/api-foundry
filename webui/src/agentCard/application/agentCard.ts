// The agent that serves an API as its page tells it: Foundry reads its card beside the contract and checks its form; the page only lays it out.
import type { AgentScheme, ApiAgentCard, RefusedAgentCard } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { ownerText } from '../../shared/kernel/apiFacts';
import { dayAndTime } from '../../shared/kernel/written';
import type { AgentCardGateway } from './AgentCardGateway';

// The agent worth a tab; none when the API has no card and its team has nothing to correct.
export async function readAgentCard(gateway: AgentCardGateway, name: string): Promise<ApiAgentCard | null> {
  const agent = await gateway.apiAgentCard(name);
  return agent.card || agent.refused ? agent : null;
}

// « Déclaré par l'équipe sinistres-team. Foundry vérifie la forme de la carte et n'appelle jamais l'agent. Modifiée le 2026-12-20. »
export function originText(label: Label, { owner, card }: ApiAgentCard): string {
  const changed = dayAndTime(card?.changedAt);
  return [label('ui.agent.origin', ownerText(label, owner)), ...(changed ? [label('ui.agent.changed', changed[0])] : [])].join(' ');
}

// « OpenID Connect : https://login.example.com/… »; the kind alone when the card says nothing more.
export function schemeText(label: Label, scheme: AgentScheme): string {
  const kind = label(`ui.agent.scheme.${scheme.kind}`);
  return scheme.detail === null ? kind : label('ui.agent.scheme.detailed', kind, scheme.detail);
}

// Each place the team corrects, and what is expected there: « skills : une liste d'au moins un élément est attendue. »
export function faultLines(label: Label, refused: RefusedAgentCard): string[] {
  return refused.faults.map(({ place, expected }) => label(`ui.agent.expected.${expected}`, place || label('ui.agent.wholeFile')));
}
