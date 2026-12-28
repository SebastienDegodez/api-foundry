// The ViewModel of the tab « Agent » of an API: its card already read (useApiAgentCard), written in the person's language. The texts of the
// card are the team's own, shown as they are.
import type { AgentAddress, AgentSkill, ApiAgentCard } from '../../../shared/kernel/foundry';
import { labelOf, type Labels } from '../../../shared/kernel/labels';
import { faultLines, originText, schemeText } from '../../application/agentCard';

export type AgentCardViewModelInput = { agent: ApiAgentCard; labels: Labels };

export type AgentCardViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The card published; none when the only one is to correct.
  card: {
    name: string; version: string; description: string; origin: string; skills: AgentSkill[]; addresses: AgentAddress[];
    // Each means of authentication: the name the card gives it, and what it is; empty when the card asks for none.
    authentication: { name: string; text: string }[];
  } | null;
  // What the owner team alone reads of the card that is not published, and whether an older one is shown below; none otherwise.
  refused: { title: string; consequence: string; lines: string[] } | null;
};

export function useAgentCardViewModel({ agent, labels }: AgentCardViewModelInput): AgentCardViewModel {
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const { card, refused } = agent;
  return {
    label,
    card: card && {
      name: card.name, version: label('ui.agent.version', card.version), description: card.description, origin: originText(label, agent), skills: card.skills,
      addresses: card.addresses, authentication: card.authentication.map(scheme => ({ name: scheme.name, text: schemeText(label, scheme) }))
    },
    refused: refused && {
      title: label('ui.agent.refused', refused.file), consequence: label(card ? 'ui.agent.refused.kept' : 'ui.agent.refused.none'), lines: faultLines(label, refused)
    }
  };
}
