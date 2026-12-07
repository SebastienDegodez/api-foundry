import { useCallback, useEffect, useState } from 'react';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import type { TeamSetup, TrafficCoverage } from '../shared/kernel/foundry';
import { connections } from '../shared/application/navigation';

export type Connections = {
  // What the first launch recorded: null until read, or when the team space does not answer.
  setup: TeamSetup | null;
  links: ReturnType<typeof connections>;
  // The first launch just recorded (Onboarding's « Finish setup »): kept, and the connections read again.
  recorded: (setup: TeamSetup) => void;
  // How many times the connections were read again: what else the page frame reads with them follows it.
  round: number;
};

// What the page frame shows standalone beside the screens (PRD §19 « Foundry autonome », zone 2): the first launch of
// the team space, whether Microcks answers and whether traffic comes. Read once per API, and again once a first launch
// is recorded; an answer that arrives after the API changed is dropped. Inside a host page nothing is read: the host
// shows its own.
export function useConnections(api: FoundryApi, standalone: boolean): Connections {
  const [setup, setSetup] = useState<TeamSetup | null>(null);
  // undefined until asked, null when the resource does not answer.
  const [microcks, setMicrocks] = useState<boolean | null | undefined>(undefined);
  const [traffic, setTraffic] = useState<TrafficCoverage | null | undefined>(undefined);
  const [round, setRound] = useState(0);

  useEffect(() => {
    if (!standalone) {
      return;
    }
    let current = true;
    api.teamSetup().then(read => current && setSetup(read), () => current && setSetup(null));
    return () => {
      current = false;
    };
  }, [api, standalone]);

  useEffect(() => {
    if (!standalone) {
      return;
    }
    let current = true;
    api.microcksApis().then(() => current && setMicrocks(true), () => current && setMicrocks(null));
    api.trafficCoverage().then(read => current && setTraffic(read), () => current && setTraffic(null));
    return () => {
      current = false;
    };
  }, [api, standalone, round]);

  const recorded = useCallback((read: TeamSetup) => {
    setSetup(read);
    setRound(count => count + 1);
  }, []);

  return { setup, links: connections({ setup, microcks, traffic }), recorded, round };
}
