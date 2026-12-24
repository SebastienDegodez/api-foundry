// The ViewModel of the visibility of an API (A5.2, principle 7), beside its name on its page: its level, public, internal
// or private; the ⓘ icon that opens the help, who may read the API at each level and that, unless public, neither a person
// nor an agent reads it without signing in; the journal of its decisions; and, for its owner team only, the choice of a new
// level. Foundry refuses anyone else « réservé à l'équipe propriétaire », and public to anyone but an administrator, a
// refusal the shell shows; a failed reading leaves the zone hidden and the rest of the page shown, the page of the API
// saying itself when the API is unknown; an answer is dropped when it is no longer the one asked for (another API, a new gateway, or the
// end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import type { ApiVisibility, Visibility } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { VisibilityGateway } from '../../application/VisibilityGateway';
import { chooseVisibility, decisionLine, helpLines, LEVELS, levelLabel, readApiVisibility } from '../../application/visibility';

export type ApiVisibilityViewModelInput = {
  api: VisibilityGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type VisibilityForm = {
  // The level chosen, the one in force until the owner team picks another.
  chosen: Visibility;
  options: { value: Visibility; label: string }[];
  canSave: boolean;
  busy: boolean;
  // Why a member of the owner team who does not manage its APIs cannot change it; null when they may.
  missingRight: string | null;
};

export type ApiVisibilityViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Shown once read.
  shown: boolean;
  level: Visibility;
  // « Visibilité : Interne ».
  levelText: string;
  helpOpen: boolean;
  // Escape closes the help, which lies over the page.
  toggleHelp: () => void;
  // Who may read the API at each level, the level in force marked.
  help: { level: Visibility; text: string; current: boolean }[];
  // The decisions, the most recent first: « Inès · 2026-12-20 · visibilité : interne → publique ».
  journal: string[];
  // For the owner team only; disabled for a member who does not manage its APIs.
  form: VisibilityForm | null;
  choose: (visibility: Visibility) => void;
  save: () => void;
};

export function useApiVisibilityViewModel({ api, name, labels, onRefusal }: ApiVisibilityViewModelInput): ApiVisibilityViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [read, setRead] = useState<ApiVisibility | null>(null);
  const [draft, setDraft] = useState<Visibility | null>(null);
  const [busy, setBusy] = useState(false);
  const [helpOpen, setHelpOpen] = useState(false);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setRead(null);
    setDraft(null);
    setBusy(false);
    readApiVisibility(api, name).then(answer => {
      if (thisReading === reading.current) {
        setRead(answer);
      }
    }, () => undefined);
    return () => {
      reading.current++;
    };
  }, [api, name]);

  // Open, the help lies over the page: Escape closes it, wherever the focus is.
  useEffect(() => {
    if (!helpOpen) {
      return undefined;
    }
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setHelpOpen(false);
      }
    };
    window.addEventListener('keydown', closeOnEscape);
    return () => window.removeEventListener('keydown', closeOnEscape);
  }, [helpOpen]);

  const level = read?.visibility ?? 'internal';
  const chosen = draft ?? level;
  const form = read && (read.team ?? read.missingRightIn) !== null
    ? {
      chosen,
      options: LEVELS.map(value => ({ value, label: levelLabel(labels, value) })),
      canSave: read.team !== null && !busy && chosen !== level,
      busy,
      missingRight: read.missingRightIn && label('ui.manage.missing', read.missingRightIn)
    }
    : null;

  return {
    label,
    shown: read !== null,
    level,
    levelText: label('ui.visibility.level', levelLabel(labels, level)),
    helpOpen,
    toggleHelp: () => setHelpOpen(open => !open),
    help: helpLines(labels).map(line => ({ ...line, current: line.level === level })),
    journal: (read?.decisions ?? []).map(decision => decisionLine(labels, decision)),
    form,
    choose: setDraft,
    save: () => {
      if (!form?.canSave) {
        return;
      }
      const thisReading = reading.current;
      setBusy(true);
      onRefusal(null);
      chooseVisibility(api, name, chosen).then(answer => {
        if (thisReading === reading.current) {
          setRead(answer);
          setDraft(null);
          setBusy(false);
        }
      }, error => {
        if (thisReading === reading.current) {
          setDraft(null);
          setBusy(false);
          reportRefusal(refusalOf(error));
        }
      });
    }
  };
}
