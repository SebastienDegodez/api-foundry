// The ViewModel of the page « Pour les agents » (EP-002-S03). Stub of the acceptance design: the green writes it.
import type { Labels, Refusal } from '../../../shared/kernel/labels';
import type { AgentsGateway } from '../../application/AgentsGateway';
import type { AlsoItem, ToolRow } from '../../application/agents';

export type AgentsViewModelInput = {
  api: AgentsGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  copyText?: (text: string) => Promise<void>;
};

export type AgentsPage = {
  address: string | null;
  command: string | null;
  pills: string[];
  tools: ToolRow[];
  count: string;
  also: AlsoItem[];
};

export type AgentsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  page: AgentsPage | null;
  copied: boolean;
  copy: () => void;
};

export function useAgentsViewModel(_input: AgentsViewModelInput): AgentsViewModel {
  return { label: key => key, page: null, copied: false, copy: () => undefined };
}
