import { useEffect, useState } from 'react';
import type { FoundryApi, TeamSetup, TrafficCoverage } from '../ports/FoundryApi';
import { connections } from '../usecases/navigation';

export type Connections = {
  // What the first launch recorded: null until read, or when the team space does not answer.
  setup: TeamSetup | null;
  links: ReturnType<typeof connections>;
  // The first launch just recorded (Onboarding's « Finish setup »).
  recorded: (setup: TeamSetup) => void;
};

// What the page frame shows standalone beside the screens (PRD §19 « Foundry autonome », zone 2): the first launch of
// the team space, whether Microcks answers and whether traffic comes. Read once per API; an answer that arrives after the
// API changed is dropped. Inside a host page nothing is read: the host shows its own.
export function useConnections(api: FoundryApi, standalone: boolean): Connections {
  const [setup, setSetup] = useState<TeamSetup | null>(null);
  // undefined until asked, null when the resource does not answer.
  const [microcks, setMicrocks] = useState<boolean | null | undefined>(undefined);
  const [traffic, setTraffic] = useState<TrafficCoverage | null | undefined>(undefined);

  useEffect(() => {
    if (!standalone) {
      return;
    }
    let current = true;
    api.teamSetup().then(read => current && setSetup(read), () => current && setSetup(null));
    api.microcksApis().then(() => current && setMicrocks(true), () => current && setMicrocks(null));
    api.trafficCoverage().then(read => current && setTraffic(read), () => current && setTraffic(null));
    return () => {
      current = false;
    };
  }, [api, standalone]);

  return { setup, links: connections({ setup, microcks, traffic }), recorded: setSetup };
}
