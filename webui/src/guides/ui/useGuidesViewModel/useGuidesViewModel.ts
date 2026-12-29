// The ViewModel of the tab « Guides » of an API: the list of its guides, the first one opened, and the text of the one chosen, read
// when it is asked. The texts are kept while the tab is open; one that could not be read is asked again when its guide is chosen again. An answer is dropped once another guide is chosen or the tab is closed.
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import type { ApiGuides } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { changedText, leftOutLines, originText } from '../../application/guides';
import type { GuidesGateway } from '../../application/GuidesGateway';

export type GuidesViewModelInput = {
  api: GuidesGateway;
  // The name of the API whose page is open.
  name: string;
  // Its guides, already read (useApiGuides).
  guides: ApiGuides;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
};

export type GuidesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // « Guides de acme-payments ».
  listed: string;
  // Each guide by its title, in the order of the team; the one opened.
  entries: { name: string; title: string; opened: boolean }[];
  // The guide opened, its Markdown once read, and whether it could not be; none when every guide was left out.
  guide: { name: string; title: string; origin: string; changed: string | null; text: string | null; failed: boolean } | null;
  // What the owner team alone is told of the guides that are not shown.
  leftOut: string[];
  // Whether that team is told that the other teams do not read them.
  sharedWithPrivate: boolean;
  open: (guide: string) => void;
};

export function useGuidesViewModel({ api, name, guides, labels, onRefusal }: GuidesViewModelInput): GuidesViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal) => onRefusal(refusal));
  const [chosen, setChosen] = useState<string | null>(null);
  const [texts, setTexts] = useState<Record<string, string>>({});
  const [failed, setFailed] = useState<string | null>(null);
  const opened = guides.guides.find(guide => guide.name === chosen) ?? guides.guides[0] ?? null;
  const asked = opened && texts[opened.name] === undefined && opened.name !== failed ? opened.name : null;

  useEffect(() => {
    let open = true;
    if (asked !== null) {
      api.apiGuide(name, asked).then(guide => {
        if (open) {
          setTexts(read => ({ ...read, [asked]: guide.text }));
        }
      }, error => {
        if (open) {
          setFailed(asked);
          reportRefusal(refusalOf(error));
        }
      });
    }
    return () => {
      open = false;
    };
  }, [api, name, asked]);

  return {
    label,
    listed: label('ui.guides.of', name),
    entries: guides.guides.map(guide => ({ name: guide.name, title: guide.title, opened: guide === opened })),
    guide: opened && {
      name: opened.name, title: opened.title, origin: originText(label, guides), changed: changedText(label, opened), text: texts[opened.name] ?? null, failed: opened.name === failed
    },
    leftOut: leftOutLines(label, guides),
    sharedWithPrivate: guides.sharedWithPrivate,
    open: guide => {
      setChosen(guide);
      setFailed(null);
    }
  };
}
