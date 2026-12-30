// The ViewModel of the migration guides of an API (FR-304, FR-410, NFR-02), under its « Changements » page: for a person of
// its owner team, each guide Foundry proposed for a breaking change, its calls before and after, an explanation to correct,
// « Accepter et publier » and « Rejeter »; for anyone else, the guides published, « relu par … le … ». Every guide is
// Foundry's, written by no AI; the page decides nothing but the explanation. A refusal is shown by the shell; an answer is
// dropped when it is no longer the one asked for (another API, a new gateway, or the end of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { MigrationGuidesGateway } from '../../application/MigrationGuidesGateway';
import {
  acceptable,
  acceptMigrationGuide,
  areOfChannels,
  guideCards,
  readMigrationGuides,
  rejectMigrationGuide,
  type GuideCard,
  type MigrationGuidesPage
} from '../../application/migrationGuides';

export type MigrationGuidesViewModelInput = {
  api: MigrationGuidesGateway;
  // The name of the API whose page is open.
  name: string;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type MigrationGuideItem = GuideCard & {
  // The explanation as the owner team corrects it, while the guide is proposed and the person reviews it.
  draft: string | null;
  // Whether « Accepter et publier » can be pressed: an explanation of 1 to 4000 characters, nothing being sent.
  canAccept: boolean;
  busy: boolean;
};

export type MigrationGuidesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // Shown to the owner team only: anyone else reads each guide published under its change (EP-003-S09).
  shown: boolean;
  title: string;
  // « Rien n'est publié sans l'accord de payments-team. », for the owner team only.
  intro: string | null;
  guides: MigrationGuideItem[];
  edit: (guide: string, explanation: string) => void;
  accept: (guide: string) => void;
  reject: (guide: string) => void;
};

export function useMigrationGuidesViewModel({ api, name, labels, onRefusal }: MigrationGuidesViewModelInput): MigrationGuidesViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [page, setPage] = useState<MigrationGuidesPage | null>(null);
  const [drafts, setDrafts] = useState<Record<string, string>>({});
  const [busy, setBusy] = useState<string | null>(null);
  // The reading of one API through one gateway: another API, a new gateway, or the end of the screen, closes it.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setPage(null);
    setDrafts({});
    setBusy(null);
    readMigrationGuides(api, name).then(read => {
      if (thisReading === reading.current) {
        setPage(read);
      }
    }, error => thisReading === reading.current && reportRefusal(refusalOf(error)));
    return () => {
      reading.current++;
    };
  }, [api, name]);

  const cards = page ? guideCards(labels, page.guides) : [];
  const reviewing = page?.team != null;
  const draftOf = (card: GuideCard) => drafts[card.id] ?? card.proposedExplanation;

  const decide = (guide: string, decision: () => Promise<MigrationGuidesPage>) => {
    const thisReading = reading.current;
    setBusy(guide);
    onRefusal(null);
    decision().then(review => {
      if (thisReading === reading.current) {
        setPage(review);
        setBusy(null);
      }
    }, error => {
      if (thisReading === reading.current) {
        setBusy(null);
        reportRefusal(refusalOf(error));
      }
    });
  };

  return {
    label,
    shown: reviewing,
    title: label('ui.migrationGuides.title'),
    intro: reviewing ? label(areOfChannels(page?.guides ?? []) ? 'ui.migrationGuides.event.intro' : 'ui.migrationGuides.intro', page?.team) : null,
    guides: cards.map(card => {
      const draft = reviewing && card.state === 'proposed' ? draftOf(card) : null;
      return { ...card, draft, canAccept: draft !== null && acceptable(draft) && busy === null, busy: busy === card.id };
    }),
    edit: (guide, explanation) => setDrafts(current => ({ ...current, [guide]: explanation })),
    accept: guide => {
      const card = cards.find(candidate => candidate.id === guide);
      if (card) {
        decide(guide, () => acceptMigrationGuide(api, name, guide, draftOf(card)));
      }
    },
    reject: guide => decide(guide, () => rejectMigrationGuide(api, name, guide))
  };
}
