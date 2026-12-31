// The ViewModel of what « Connecter un agent » opens in the top bar (#1163): the address of API Foundry MCP and the command that
// adds it to Claude Code, each to copy without leaving the screen open. Read when it opens; an answer that comes once it is
// closed is dropped. A person of no team has nothing to connect an agent for: nothing is read.
import { useEffect, useEffectEvent, useState } from 'react';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { AgentConnection } from '../../../shared/kernel/foundry';
import type { AgentsGateway } from '../../application/AgentsGateway';
import { connectCommand } from '../../application/agents';

export type AgentLinkViewModelInput = {
  api: Pick<AgentsGateway, 'agentConnection'>;
  labels: Labels;
  // Whether the person belongs to no team.
  outside: boolean;
  onRefusal: (refusal: Refusal | null) => void;
  onJoin: () => void;
  // Opens the page that tells what the agent can do.
  onMore: () => void;
  copyText?: (text: string) => Promise<void>;
};

// What there is to copy: its words (« address », « command ») and its text.
export type CopiedPart = { part: 'address' | 'command'; text: string };

export type AgentLinkViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  outside: boolean;
  // Null until it is read; empty when the instance publishes no address.
  parts: CopiedPart[] | null;
  copied: CopiedPart['part'] | null;
  onCopy: (part: CopiedPart) => void;
  onJoin: () => void;
  onMore: () => void;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

function partsOf(connection: AgentConnection): CopiedPart[] {
  const command = connectCommand(connection);
  return connection.address === null || command === null ? [] : [{ part: 'address', text: connection.address }, { part: 'command', text: command }];
}

export function useAgentLinkViewModel({ api, labels, outside, onRefusal, onJoin, onMore, copyText = clipboard }: AgentLinkViewModelInput): AgentLinkViewModel {
  const reportRefusal = useEffectEvent((error: unknown) => onRefusal(refusalOf(error)));
  const [parts, setParts] = useState<CopiedPart[] | null>(null);
  const [copied, setCopied] = useState<CopiedPart['part'] | null>(null);
  useEffect(() => {
    if (outside) {
      return undefined;
    }
    let open = true;
    api.agentConnection().then(read => open && setParts(partsOf(read)), error => open && reportRefusal(error));
    return () => {
      open = false;
    };
  }, [api, outside]);
  return {
    label: (key, ...parameters) => labelOf(labels, key, ...parameters),
    outside,
    parts,
    copied,
    onCopy: ({ part, text }) => {
      // Emptied first, so that a second copy is announced too.
      setCopied(null);
      copyText(text).then(() => setCopied(part), error => onRefusal(refusalOf(error)));
    },
    onJoin,
    onMore
  };
}
