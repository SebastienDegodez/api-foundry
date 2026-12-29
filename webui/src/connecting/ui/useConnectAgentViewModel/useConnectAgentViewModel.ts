// The ViewModel of the page « Connecter un agent » (A6.5): the agent that waits, the space and the rights the person ticks for it. Once
// connected, the browser goes on to the identity provider, as API Foundry MCP asked; for an agent already connected, on a click.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { WaitingAgents } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useAgentAdministration, type AdministrationForm } from '../../../shared/useAgentAdministration/useAgentAdministration';
import { countOf, given, signInAsked, standingOf, type Ticked } from '../../application/connecting';
import type { ConnectingGateway } from '../../application/ConnectingGateway';

export type ConnectAgentViewModelInput = {
  api: ConnectingGateway;
  labels: Labels;
  // The query of the address of the page, and how the browser leaves it.
  search: string;
  leaveTo: (address: string) => void;
};

export type ConnectForm = {
  intro: string;
  // The agents to choose among; null when one alone waits.
  agents: { chosen: string; all: string[]; choose: (client: string) => void } | null;
  space: string;
  spaces: string[];
  chooseSpace: (space: string) => void;
  rights: { key: 'read' | 'propose'; text: string; hint: string; ticked: boolean; closed: boolean; tick: (ticked: boolean) => void }[];
  // What the person administers in the space and may give; null when they administer nothing there.
  administration: AdministrationForm | null;
  submit: string;
  ready: boolean;
  busy: boolean;
  connect: () => void;
  refuse: () => void;
};

export type ConnectAgentViewModel = {
  label: Label;
  form: ConnectForm | null;
  // What there is to read in place of the form; null while it is shown, or nothing is known.
  said: { title: string; text: string } | null;
  // Goes on for an agent already connected, on a click: the link may be that of somebody else.
  goOn: { text: string; busy: boolean; go: () => void } | null;
  refusal: string | null;
};

// The label of the button by the number of rights ticked.
const SUBMIT = ['none', 'one', 'many'] as const;

type Done = 'connected' | 'refused';

export function useConnectAgentViewModel({ api, labels, search, leaveTo }: ConnectAgentViewModelInput): ConnectAgentViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const [read, setRead] = useState<WaitingAgents | null>(null);
  const [client, setClient] = useState<string | null>(null);
  const [space, setSpace] = useState<string | null>(null);
  const [asked, setAsked] = useState<Ticked>({ read: true, propose: false });
  const [busy, setBusy] = useState(false);
  const [done, setDone] = useState<Done | null>(null);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  const left = useRef(false);

  // Goes on to the identity provider, once; stays when the person opened the page by themselves.
  const goOn = useCallback(async () => {
    const request = signInAsked(search);
    if (request && !left.current) {
      left.current = true;
      try {
        leaveTo(await api.agentSignIn(request));
      } catch (error) {
        left.current = false;
        throw error;
      }
    }
  }, [api, search, leaveTo]);

  useEffect(() => {
    let current = true;
    api.waitingAgents().then(agents => current && setRead(agents), (error: unknown) => current && setRefusal(refusalOf(error)));
    return () => {
      current = false;
    };
  }, [api]);

  const chosen = read?.spaces.find(({ id }) => id === space) ?? read?.spaces[0];
  const agent = client ?? read?.agents[0]?.client ?? '';
  const administration = useAgentAdministration(label, chosen);
  const ticked = given(asked, chosen, administration.given !== null);
  const count = countOf(ticked) + (administration.given ? 1 : 0);

  const run = async (steps: () => Promise<void>) => {
    setBusy(true);
    setRefusal(null);
    try {
      await steps();
    } catch (error) {
      setRefusal(refusalOf(error));
    } finally {
      setBusy(false);
    }
  };

  const formOf = (agents: WaitingAgents): ConnectForm => ({
    intro: label('ui.connectAgent.intro', agent),
    agents: agents.agents.length > 1 ? { chosen: agent, all: agents.agents.map(one => one.client), choose: another => {
      setClient(another);
      administration.forget();
    } } : null,
    space: chosen?.id ?? '',
    spaces: agents.spaces.map(({ id }) => id),
    chooseSpace: setSpace,
    rights: [
      // To propose or to administer reads: the reading stays ticked with it.
      { key: 'read', text: label('ui.connectAgent.read'), hint: label('ui.connectAgent.read.hint'), ticked: ticked.read, closed: ticked.propose || administration.given !== null,
        tick: value => setAsked(now => ({ ...now, read: value })) },
      { key: 'propose', text: label('ui.connectAgent.propose'), ticked: ticked.propose, closed: chosen?.mayPropose !== true,
        hint: label(chosen?.mayPropose === true ? 'ui.connectAgent.propose.hint' : 'ui.connectAgent.propose.closed'), tick: value => setAsked(now => ({ ...now, propose: value })) }
    ],
    administration: administration.form,
    submit: label(`ui.connectAgent.submit.${SUBMIT[Math.min(count, 2)]}`, count),
    ready: chosen !== undefined && count > 0,
    busy,
    connect: () => {
      if (chosen) {
        void run(async () => {
          await api.connectAgent({ client: agent, space: chosen.id, mayPropose: ticked.propose, ...(administration.given ? { administration: administration.given } : {}) });
          setDone('connected');
          await goOn();
        });
      }
    },
    refuse: () => void run(async () => {
      await api.refuseAgent(agent);
      setDone('refused');
    })
  });

  // Already connected before the page opened, and asked by API Foundry MCP; the button stays after a click that failed.
  const resumes = signInAsked(search) !== null && done !== 'refused' && read !== null && (done === 'connected' || standingOf(read) === 'connected');
  const standing = done ?? (read && (resumes ? 'resumes' : standingOf(read)));
  return {
    label,
    form: read && standing === 'waiting' ? formOf(read) : null,
    said: standing && standing !== 'waiting' ? { title: label(`ui.connectAgent.${standing}`), text: label(`ui.connectAgent.${standing}.text`) } : null,
    goOn: resumes ? { text: label('ui.connectAgent.continue'), busy, go: () => void run(goOn) } : null,
    refusal: refusal && refusalText(labels, refusal)
  };
}
