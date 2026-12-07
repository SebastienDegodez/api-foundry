import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import type { TeamSettings } from '../shared/kernel/foundry';
import { refusalOf, type Refusal } from '../shared/application/labels';

export type TeamSpace = {
  // The settings of the team space; null until read.
  settings: TeamSettings | null;
  // Reads them again, once a first launch is recorded.
  reread: () => void;
};

// The team space of the person, read at each new API; an answer that arrives after the API changed is dropped. An
// administrator may belong to no team space: « #admin » leaves that refusal out.
export function useTeamSpace(api: FoundryApi, administration: boolean, onRefusal: (refusal: Refusal) => void): TeamSpace {
  const [settings, setSettings] = useState<TeamSettings | null>(null);
  // The reading now: closed during the commit of a new API, before any answer of the previous one can be read as current.
  const scope = useRef(0);
  useLayoutEffect(() => {
    const mine = ++scope.current;
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api, administration, onRefusal]);
  useEffect(() => {
    const mine = scope.current;
    const current = () => mine === scope.current;
    api.teamSpace().then(
      read => current() && setSettings(read),
      (error: unknown) => current() && !administration && onRefusal(refusalOf(error))
    );
  }, [api, administration, onRefusal]);
  const reread = () => {
    api.teamSpace().then(setSettings, (error: unknown) => onRefusal(refusalOf(error)));
  };
  return { settings, reread };
}
