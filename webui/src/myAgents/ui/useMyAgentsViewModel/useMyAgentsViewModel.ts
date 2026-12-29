// The ViewModel of the page « Mes agents » (A6.10): the agents the person connected, what each may do, changed at once, and its end, confirmed in a
// window. A refusal of a change is written on the agent it is about; one of the list is shown by the shell.
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import { chargesOf } from '../../../shared/kernel/agentAdministration';
import { isGone } from '../../../shared/kernel/agentsInService';
import type { AdministrationGiven, WaitingAgents } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { SpaceChoice } from '../../../shared/kernel/spaces';
import { useAgentAdministration, type AdministrationForm } from '../../../shared/useAgentAdministration/useAgentAdministration';
import { useAgentHistory, type AgentHistoryViewModel } from '../../../shared/useAgentHistory/useAgentHistory';
import { useTokenRevocation, type TokenRevocation } from '../../../shared/useTokenRevocation/useTokenRevocation';
import type { MyAgentsGateway } from '../../application/MyAgentsGateway';
import { agentRows, waitingText, type AgentRow } from '../../application/myAgents';

export type MyAgentsViewModelInput = {
  api: MyAgentsGateway;
  labels: Labels;
  // The team spaces where the person has a role, with their names.
  spaces: SpaceChoice[];
  onRefusal: (refusal: Refusal | null) => void;
  // Opens the page « Connecter un agent ».
  onConnect: () => void;
};

// What the agents administer (A6.8): given on the card of one at a time, taken back at once.
export type AgentAdministrationViewModel = {
  // Whether the person administers something in the space of this agent.
  // Whether what they administer is known: the page says that it is nothing only then.
  known: boolean;
  mayGive: (row: AgentRow) => boolean;
  openOf: string | null;
  toggle: (row: AgentRow) => void;
  form: AdministrationForm | null;
  ready: boolean;
  give: (row: AgentRow) => void;
  withdraw: (row: AgentRow) => void;
};

export type MyAgentsViewModel = {
  label: Label;
  // The agents that wait for the person: « 1 agent attend votre réponse »; null when none does.
  waiting: { text: string; answer: () => void } | null;
  // Null until the agents are read.
  rows: AgentRow[] | null;
  // Gives or takes back the right to propose; it does nothing more while Foundry answers.
  change: (row: AgentRow) => void;
  changing: boolean;
  administration: AgentAdministrationViewModel;
  refusalOf: (id: string) => string | null;
  // What a screen reader hears once a right has changed or an agent is disconnected; empty before.
  said: string;
  disconnection: TokenRevocation;
  history: AgentHistoryViewModel;
};

export function useMyAgentsViewModel({ api, labels, spaces, onRefusal, onConnect }: MyAgentsViewModelInput): MyAgentsViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((error: unknown) => onRefusal(refusalOf(error)));
  const [agents, setAgents] = useState<Awaited<ReturnType<MyAgentsGateway['myAgents']>>['agents'] | null>(null);
  const [waiting, setWaiting] = useState<WaitingAgents | null>(null);
  const [openOf, setOpenOf] = useState<string | null>(null);
  const [changing, setChanging] = useState(false);
  const [refused, setRefused] = useState<{ id: string; refusal: Refusal } | null>(null);
  const [said, setSaid] = useState('');
  // The last reading asked: a former one that answers later, or once the page is left, is dropped.
  const asked = useRef(0);

  const reload = useCallback(async () => {
    const mine = ++asked.current;
    try {
      const read = await api.myAgents();
      if (mine === asked.current) {
        setAgents(read.agents);
      }
    } catch (error) {
      if (mine === asked.current) {
        reportRefusal(error);
      }
    }
  }, [api]);

  useEffect(() => {
    let left = false;
    setAgents(null);
    void reload();
    // Without it, the page only says nothing of those that wait, and gives nothing to administer.
    api.waitingAgents().then(read => !left && setWaiting(read), () => undefined);
    return () => {
      left = true;
      asked.current++;
    };
  }, [api, reload]);

  const disconnection = useTokenRevocation({
    texts: 'ui.myAgents.disconnect', label, labels, source: api, revoke: id => api.disconnectAgent(id), onRevoked: () => {
      setSaid('');
      void reload();
    },
    onRefused: refusal => {
      if (isGone(refusal)) {
        void reload();
      }
    }
  });

  // A space the person is no longer in is written by its identifier.
  const rows = agents && agentRows(label, agents, id => spaces.find(choice => choice.id === id)?.text ?? id);
  const history = useAgentHistory({ label, labels, agents: rows, source: api });

  const spaceOf = (row: AgentRow | undefined) => waiting?.spaces.find(({ id }) => id === row?.space);
  const administration = useAgentAdministration(label, spaceOf(rows?.find(({ id }) => id === openOf)));

  // Changes one right of an agent, then says it: nothing more while Foundry answers.
  const change = async (id: string, act: () => Promise<void>, done: string) => {
    if (changing) {
      return;
    }
    setChanging(true);
    setRefused(null);
    setSaid('');
    disconnection.hush();
    try {
      await act();
      setSaid(done);
      setOpenOf(null);
      administration.forget();
      await reload();
    } catch (error) {
      const refusal = refusalOf(error);
      if (isGone(refusal)) {
        // Its card goes with the next reading: the shell says why.
        onRefusal(refusal);
        await reload();
      } else {
        setRefused({ id, refusal });
      }
    } finally {
      setChanging(false);
    }
  };

  const text = waitingText(label, waiting?.agents.length ?? 0);
  return {
    label,
    waiting: text === null ? null : { text, answer: onConnect },
    rows,
    change: ({ id, name, mayPropose }) => void change(id, () => api.letAgentPropose(id, !mayPropose), label(mayPropose ? 'ui.myAgents.withdrawn' : 'ui.myAgents.givenNow', name)),
    changing,
    administration: {
      known: waiting !== null,
      mayGive: row => chargesOf(spaceOf(row)).length > 0,
      openOf,
      toggle: ({ id }) => {
        setOpenOf(now => (now === id ? null : id));
        administration.forget();
      },
      form: administration.form,
      ready: administration.given !== null,
      give: ({ id, name }) => {
        const given: AdministrationGiven | null = administration.given;
        if (given) {
          void change(id, () => api.giveAgentAdministration(id, given), label('ui.myAgents.administration.given', name));
        }
      },
      withdraw: ({ id, name }) => void change(id, () => api.withdrawAgentAdministration(id), label('ui.myAgents.administration.withdrawn', name))
    },
    refusalOf: id => (refused?.id === id ? refusalText(labels, refused.refusal) : null),
    said: disconnection.said || said,
    disconnection,
    history
  };
}
