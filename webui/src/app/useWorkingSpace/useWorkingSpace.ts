import { useCallback, useEffect, useState } from 'react';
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
  // Foundry answered that they have a role in none.
  none: boolean;
  // They administer the instance; known a moment later for who has a role somewhere, whose screens do not wait for it.
  administers: boolean;
  chosen: string | undefined;
  // The name a space of theirs is shown under, beside its identifier; none without one.
  nameOf: (space: string) => string | null | undefined;
  administered: (space: string) => boolean;
  readOnly: boolean;
  // The APIs they may change there although they only read it.
  givenApis: readonly string[];
  choose: (space: string) => void;
  // Asks again which spaces are theirs and what they may change there: they may have changed their own rights.
  askAgain: () => void;
};

const NONE: readonly string[] = [];

// Asked once the page is known to be a workspace: a person of a partner company has no team space.
export function useWorkingSpace(api: FoundryApi, wanted: boolean): WorkingSpace {
  const [read, setRead] = useState<{ api: FoundryApi; spaces: MyTeamSpace[] | null; administers: boolean } | null>(null);
  const [last, setLast] = useState(keptSpace);
  const [round, setRound] = useState(0);
  const askAgain = useCallback(() => setRound(before => before + 1), []);
  useEffect(() => {
    if (!wanted) {
      return;
    }
    let current = true;
    api.myTeamSpaces().then(
      async answer => {
        const spaces = Array.isArray(answer.spaces) ? answer.spaces : null;
        const asked = api.teamSpaces().then(({ manageable }) => manageable, () => false);
        if (spaces?.length !== 0 && current) {
          setRead(before => ({ api, spaces, administers: before?.api === api && before.administers }));
        }
        const administers = await asked;
        if (current) {
          setRead({ api, spaces, administers });
        }
      },
      // Asked again without an answer: what was known stays.
      () => current && setRead(before => before?.api === api ? before : { api, spaces: null, administers: false })
    );
    return () => {
      current = false;
    };
  }, [api, wanted, round]);
  const known = read?.api === api;
  const spaces = (known && read.spaces) || [];
  const working = spaces.find(space => space.name === last) ?? spaces[0];
  return {
    reading: !known,
    spaces: spaces.map(space => space.name),
    none: known && read.spaces?.length === 0,
    administers: known && read.administers,
    chosen: working?.name ?? (known && !read.spaces ? last ?? undefined : undefined),
    nameOf: space => spaces.find(({ name }) => name === space)?.displayName,
    administered: space => spaces.find(({ name }) => name === space)?.administered === true,
    readOnly: working?.changeable === false,
    givenApis: working?.changeableApis ?? NONE,
    choose: space => {
      keepSpace(space);
      setLast(space);
    },
    askAgain
  };
}
