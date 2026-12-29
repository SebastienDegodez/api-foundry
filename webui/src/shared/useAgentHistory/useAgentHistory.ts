// What one agent of a list did (A6.11), opened and closed from its row, one at a time, and read page by page.
import { useEffect, useRef, useState } from 'react';
import { agentCallRows, type AgentCallRow } from '../kernel/agentCalls';
import type { AgentHistory } from '../kernel/foundry';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../kernel/labels';

export type AgentHistoryInput = {
  label: Label;
  labels: Labels;
  // The agents listed, each with the title of its history; one that leaves the list closes it. Null until they are read.
  agents: { id: string; history: string }[] | null;
  // What answers: another one closes the history.
  source: { agentHistory(id: string, page: number): Promise<AgentHistory> };
};

export type AgentHistoryViewModel = {
  label: Label;
  // The agent whose history is open; null when none is.
  openOf: string | null;
  title: string;
  toggle: (agent: { id: string }) => void;
  // Null until they are read.
  rows: AgentCallRow[] | null;
  refusal: string | null;
  // « Page 1 sur 3 »; null when all is on one page.
  page: string | null;
  // Null when there is no such page.
  newer: (() => void) | null;
  older: (() => void) | null;
};

export function useAgentHistory({ label, labels, agents, source }: AgentHistoryInput): AgentHistoryViewModel {
  const [open, setOpen] = useState<string | null>(null);
  const [read, setRead] = useState<AgentHistory | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // The last reading asked: a former one that answers later, or once the page is left, is dropped.
  const asked = useRef(0);

  const close = () => {
    asked.current++;
    setOpen(null);
    setRead(null);
    setRefusal(null);
  };
  useEffect(() => close, [source]);

  const listed = agents?.find(agent => agent.id === open);
  const gone = open !== null && agents !== null && !listed;
  useEffect(() => {
    if (gone) {
      close();
    }
  }, [gone]);

  const ask = async (id: string, page: number) => {
    const mine = ++asked.current;
    try {
      const answer = await source.agentHistory(id, page);
      if (mine === asked.current) {
        setRead(answer);
        setRefusal(null);
      }
    } catch (error) {
      if (mine === asked.current) {
        setRefusal(refusalOf(error));
      }
    }
  };

  const { number, size, total } = read?.page ?? { number: 1, size: 1, total: 0 };
  const pages = Math.max(Math.ceil(total / size), number);
  const turn = (page: number) => (open !== null && page >= 1 && page <= pages ? () => void ask(open, page) : null);
  return {
    label,
    openOf: listed?.id ?? null,
    title: listed?.history ?? '',
    toggle: ({ id }) => {
      close();
      if (open !== id) {
        setOpen(id);
        void ask(id, 1);
      }
    },
    rows: read && agentCallRows(label, labels, read.calls),
    refusal: refusal && refusalText(labels, refusal),
    page: pages > 1 ? label('ui.agentHistory.page', number, pages) : null,
    newer: turn(number - 1),
    older: turn(number + 1)
  };
}
