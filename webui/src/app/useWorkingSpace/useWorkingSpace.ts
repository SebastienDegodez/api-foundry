import { useEffect, useState } from 'react';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { keepSpace, keptSpace } from '../../shared/infrastructure/keptSpace';
import type { MyTeamSpace } from '../../shared/kernel/foundry';

// The team space the person works in (§11 Isolation, A2.2), among those where they have a role: the one they chose last,
// else the first. Whether they only read it comes from Foundry, which still checks it at each request.
export type WorkingSpace = {
  // Until Foundry says which spaces are theirs. When it cannot, the one chosen last is kept: Foundry refuses it if it is no
  // longer theirs, and the screens show it.
  reading: boolean;
  spaces: string[];
  chosen: string | undefined;
  readOnly: boolean;
  // The APIs they may change there although they only read it.
  givenApis: readonly string[];
  choose: (space: string) => void;
};

const NONE: readonly string[] = [];

// Asked once the page is known to be a workspace: a person of a partner company has no team space.
export function useWorkingSpace(api: FoundryApi, wanted: boolean): WorkingSpace {
  const [read, setRead] = useState<{ api: FoundryApi; spaces: MyTeamSpace[] | null } | null>(null);
  const [last, setLast] = useState(keptSpace);
  useEffect(() => {
    if (!wanted) {
      return;
    }
    let current = true;
    api.myTeamSpaces().then(
      answer => current && setRead({ api, spaces: Array.isArray(answer.spaces) ? answer.spaces : [] }),
      () => current && setRead({ api, spaces: null })
    );
    return () => {
      current = false;
    };
  }, [api, wanted]);
  const known = read?.api === api;
  const spaces = (known && read.spaces) || [];
  const working = spaces.find(space => space.name === last) ?? spaces[0];
  return {
    reading: !known,
    spaces: spaces.map(space => space.name),
    chosen: working?.name ?? (known && !read.spaces ? last ?? undefined : undefined),
    readOnly: working?.changeable === false,
    givenApis: working?.changeableApis ?? NONE,
    choose: space => {
      keepSpace(space);
      setLast(space);
    }
  };
}
