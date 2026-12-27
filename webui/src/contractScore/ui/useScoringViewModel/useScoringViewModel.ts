// The ViewModel of the note above the points of a contract while they are not those of its last version: they are to count, or
// every attempt failed, and the owner team has it tried again. Nothing is told once they are up to date, nor when the reading fails.
// Once tried again, the points may have moved meanwhile: who asked is told, to read them again.
import { useEffect, useRef, useState } from 'react';
import type { Scoring } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { ContractScoreGateway } from '../../application/ContractScoreGateway';

export type ScoringViewModelInput = {
  api: ContractScoreGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  // Called once a scoring was asked again.
  onRestarted: () => void;
};

export type ScoringViewModel = {
  // The title of the points, which gets the focus when the note goes with its button.
  title: FocusNode;
  // None while there is nothing to tell.
  note: ScoringNoteViewModel | null;
};

export type ScoringNoteViewModel = {
  // What gets the focus once the button is gone.
  node: FocusNode;
  text: string;
  // « Dernière note connue : », before the version and the date of the points shown.
  last: string;
  // The titles, with points shown or without; who may try again, or the button that does. None while the points are to count.
  failed: { outdated: string; none: string; owner: string | null; restart: { text: string; busy: boolean; act: () => void } | null } | null;
  refusal: string | null;
};

export function useScoringViewModel({ api, name, labels, onRestarted }: ScoringViewModelInput): ScoringViewModel {
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<Scoring | null>(null);
  const [busy, setBusy] = useState(false);
  const [refusal, setRefusal] = useState<Refusal | null>(null);
  // What was asked about one API: another one, or the end of the page, drops the answer.
  const scope = useRef(0);

  useEffect(() => {
    const mine = ++scope.current;
    setRead(null);
    setBusy(false);
    setRefusal(null);
    api.scoring(name).then(answer => mine === scope.current && setRead(answer), () => undefined);
    return () => {
      scope.current++;
    };
  }, [api, name]);

  const restart = () => {
    const mine = scope.current;
    const answered = (apply: () => void) => {
      if (mine === scope.current) {
        apply();
        setBusy(false);
        focusOn('note', 'title');
      }
    };
    setBusy(true);
    setRefusal(null);
    api.restartScoring(name).then(() => api.scoring(name))
      .then(answer => answered(() => {
        setRead(answer);
        onRestarted();
      }), (error: unknown) => answered(() => setRefusal(refusalOf(error))));
  };

  if (read?.state !== 'to-do' && read?.state !== 'failed') {
    return { title: nodeOf('title'), note: null };
  }
  return {
    title: nodeOf('title'),
    note: {
      node: nodeOf('note'),
      text: label(read.state === 'failed' ? 'ui.score.scoring.failed.why' : 'ui.score.scoring.toDo', read.version),
      last: label('ui.score.scoring.last'),
      failed: read.state === 'failed' ? {
        outdated: label('ui.score.scoring.failed'),
        none: label('ui.score.scoring.failed.none'),
        owner: read.canRestart ? null : label('ui.score.scoring.owner'),
        restart: read.canRestart ? { text: label('ui.score.scoring.restart'), busy, act: restart } : null
      } : null,
      refusal: refusal && refusalText(labels, refusal)
    }
  };
}
