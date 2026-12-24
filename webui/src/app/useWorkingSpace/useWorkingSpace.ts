import { useEffect, useState } from 'react';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { keepSpace, keptSpace } from '../../shared/infrastructure/keptSpace';
import type { MyTeamSpace } from '../../shared/kernel/foundry';

// The team space the person works in (§11 Isolation, A2.2), among those where they have a role: the one they chose last,
// else the first. A person who belongs to several names it in each request; nobody else has to. Whether they only read it
// comes from Foundry, which still checks it at each request.
export type WorkingSpace = {
  // Until Foundry says which spaces are theirs; a failure counts as none, and the screens show their own refusals.
  reading: boolean;
  spaces: string[];
  chosen: string | undefined;
  readOnly: boolean;
  choose: (space: string) => void;
};

// Asked once the page is known to be a workspace: a person of a partner company has no team space.
export function useWorkingSpace(api: FoundryApi, wanted: boolean): WorkingSpace {
  const [read, setRead] = useState<{ api: FoundryApi; spaces: MyTeamSpace[] } | null>(null);
  const [last, setLast] = useState(keptSpace);
  useEffect(() => {
    if (!wanted) {
      return;
    }
    let current = true;
    api.myTeamSpaces().then(
      answer => current && setRead({ api, spaces: Array.isArray(answer.spaces) ? answer.spaces : [] }),
      () => current && setRead({ api, spaces: [] })
    );
    return () => {
      current = false;
    };
  }, [api, wanted]);
  const spaces = read?.api === api ? read.spaces : [];
  const working = spaces.find(space => space.name === last) ?? spaces[0];
  return {
    reading: read?.api !== api,
    spaces: spaces.map(space => space.name),
    chosen: working?.name,
    readOnly: working?.changeable === false,
    choose: space => {
      keepSpace(space);
      setLast(space);
    }
  };
}
