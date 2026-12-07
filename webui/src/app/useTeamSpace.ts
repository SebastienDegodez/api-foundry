import { useEffect, useState } from 'react';
import type { FoundryApi, TeamSettings } from '../ports/FoundryApi';
import { refusalOf, type Refusal } from '../usecases/labels';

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
  useEffect(() => {
    let current = true;
    api.teamSpace().then(
      read => current && setSettings(read),
      (error: unknown) => current && !administration && onRefusal(refusalOf(error))
    );
    return () => {
      current = false;
    };
  }, [api, administration, onRefusal]);
  const reread = () => {
    api.teamSpace().then(setSettings, (error: unknown) => onRefusal(refusalOf(error)));
  };
  return { settings, reread };
}
