// The agent of the API whose page is open; none, and no tab « Agent », when no agent serves it or its card cannot be read.
import type { ApiAgentCard } from '../../../shared/kernel/foundry';
import { useBesideApi } from '../../../shared/useBesideApi/useBesideApi';
import { readAgentCard } from '../../application/agentCard';
import type { AgentCardGateway } from '../../application/AgentCardGateway';

export const useApiAgentCard = (api: AgentCardGateway, name: string | null): ApiAgentCard | null => useBesideApi(readAgentCard, api, name);
