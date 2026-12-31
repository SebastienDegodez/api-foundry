// The ViewModel of the page « Connecter un agent » of the portal (EP-002-S03, FR-206, NFR-04): the address of API Foundry MCP
// to copy and the command that adds it to Claude Code, the accesses an agent the person connects receives, the tools the
// server exposes, what else an agent reads of the portal and the command that writes the sheets of an API (P5.4). Read only, and never a token: the agent receives its own by
// an authorization flow. A refusal is shown by the shell; an answer is dropped when it is no longer the one asked for (a
// new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { AgentConnection } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { AgentsGateway } from '../../application/AgentsGateway';
import { accessPills, alsoAvailable, connectCommand, readAgentDocCommand, toolRows, toolsCount, type AlsoItem, type ToolRow } from '../../application/agents';

export type AgentsViewModelInput = {
  api: AgentsGateway;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Opens the page « La CLI de vos API » (FR-501): an agent calls the APIs from the command line too.
  onCli: () => void;
  // Writes the address where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
};

export type AgentsPage = {
  // Null while the instance publishes no address.
  address: string | null;
  command: string | null;
  pills: string[];
  tools: ToolRow[];
  count: string;
  also: AlsoItem[];
};

export type AgentsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Once the page is read.
  page: AgentsPage | null;
  // Once the address is in the clipboard.
  copied: boolean;
  copy: () => void;
  // The command that writes the sheets of an API; null until the catalogue is read, and when it cannot be.
  agentDoc: string | null;
  agentDocCopied: boolean;
  copyAgentDoc: () => void;
  onCli: () => void;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

function pageOf(labels: Labels, connection: AgentConnection, index: string): AgentsPage {
  return {
    address: connection.address,
    command: connectCommand(connection),
    pills: accessPills(labels, connection),
    tools: toolRows(labels, connection),
    count: toolsCount(labels, connection),
    also: alsoAvailable(labels, connection, index)
  };
}

export function useAgentsViewModel({ api, labels, onRefusal, onCli, copyText = clipboard }: AgentsViewModelInput): AgentsViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [connection, setConnection] = useState<AgentConnection | null>(null);
  const [agentDoc, setAgentDoc] = useState<string | null>(null);
  const [copied, setCopied] = useState<'address' | 'agentDoc' | null>(null);
  // The reading through one gateway: a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setConnection(null);
    setAgentDoc(null);
    setCopied(null);
    api.agentConnection().then(read => {
      if (thisReading === reading.current) {
        setConnection(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    // Read on its own: without the catalogue, the page only leaves the command out.
    readAgentDocCommand(api).then(command => thisReading === reading.current && setAgentDoc(command), () => undefined);
    return () => {
      reading.current++;
    };
  }, [api]);

  const copyOnce = (text: string | null | undefined, which: 'address' | 'agentDoc') => {
    if (!text) {
      return;
    }
    const thisReading = reading.current;
    copyText(text).then(() => thisReading === reading.current && setCopied(which), error => onRefusal(refusalOf(error)));
  };

  return {
    label,
    page: connection && pageOf(labels, connection, api.catalogueIndexUrl()),
    copied: copied === 'address',
    copy: () => copyOnce(connection?.address, 'address'),
    agentDoc,
    agentDocCopied: copied === 'agentDoc',
    copyAgentDoc: () => copyOnce(agentDoc, 'agentDoc'),
    onCli
  };
}
