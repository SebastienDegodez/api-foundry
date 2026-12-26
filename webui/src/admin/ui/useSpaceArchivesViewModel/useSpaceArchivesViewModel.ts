// The ViewModel of the archiving of the team spaces in the Administration (A2.2): what the person reads before they confirm, always, then
// the spaces archived, each restored at once, and the journal. Foundry refuses to archive a space that owns APIs, with their names: the
// confirmation stays open under them, so that it is tried again once they are transferred.
import { useCallback, useEffect, useRef, useState } from 'react';
import type { SpaceArchives } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import { spaceText, type SpaceChoice } from '../../../shared/kernel/spaces';
import { dayAndTime } from '../../../shared/kernel/written';
import { useFocus, type FocusNode } from '../../../shared/useFocus/useFocus';
import type { AdminGateway } from '../../application/AdminGateway';

export type SpaceArchivesViewModelInput = {
  api: Pick<AdminGateway, 'spaceArchives' | 'archiveSpace' | 'restoreSpace'>;
  labels: Labels;
  // The team spaces Foundry knows, as they are written; null for a person who does not administer the instance.
  spaces: SpaceChoice[] | null;
  // A space was archived or restored: the spaces, the claims and the APIs shown beside have changed.
  onDecided: (space: string) => void;
};

export type SpaceArchivesViewModel = {
  nodeOf: (...keys: string[]) => FocusNode;
  // What the button that archives a space is called among the others.
  archiveLabel: (text: string) => string;
  // Asks before archiving this space.
  ask: (space: string) => void;
  confirmation: { asked: string; consequences: string[]; go: string; confirm: () => void; cancel: () => void; refusal: string | null } | null;
  archived: { space: string; text: string; trace: string; restoreLabel: string; restore: () => void }[];
  // Said once read, when none is archived.
  empty: string | null;
  journal: { key: string; what: string; trace: string }[];
  deciding: boolean;
  // What the last answer did, empty before one.
  said: string;
  // Why the archived spaces cannot be read, or one of them restored.
  refusal: string | null;
};

type Refused = { from: 'confirmation' | 'list'; refusal: Refusal };

export function useSpaceArchivesViewModel({ api, labels, spaces, onDecided }: SpaceArchivesViewModelInput): SpaceArchivesViewModel {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  const administers = spaces !== null;
  const [read, setRead] = useState<SpaceArchives | null>(null);
  const [asked, setAsked] = useState<string | null>(null);
  const [deciding, setDeciding] = useState(false);
  const [said, setSaid] = useState<{ key: string; text: string } | null>(null);
  const [refused, setRefused] = useState<Refused | null>(null);
  const { nodeOf, focusOn } = useFocus();
  // The last reading or decision asked for: the answer of an older one is not shown.
  const scope = useRef(0);

  const reload = useCallback(async () => {
    const mine = ++scope.current;
    try {
      const answer = await api.spaceArchives();
      if (mine === scope.current) {
        setRead(answer);
      }
    } catch (error) {
      if (mine === scope.current) {
        setRead(null);
        setRefused({ from: 'list', refusal: refusalOf(error) });
      }
    }
  }, [api]);
  useEffect(() => {
    if (!administers) {
      return;
    }
    void reload();
    return () => {
      scope.current++;
    };
  }, [administers, reload]);

  const clear = () => {
    setRefused(null);
    setSaid(null);
  };
  // One decision at a time, whose button stays in use meanwhile, so that it keeps the focus; its answer replaces what is shown.
  const decide = (from: Refused['from'], space: string, done: { key: string; text: string }, decision: () => Promise<SpaceArchives>) => {
    if (deciding) {
      return;
    }
    const mine = ++scope.current;
    setDeciding(true);
    clear();
    decision().then(answer => {
      onDecided(space);
      if (mine === scope.current) {
        setRead(answer);
        setAsked(null);
        setSaid(done);
        setDeciding(false);
        focusOn('title');
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setDeciding(false);
        setRefused({ from, refusal: refusalOf(error) });
        // Another administrator may have been faster: the list says so.
        void reload();
      }
    });
  };

  const day = (at: string) => dayAndTime(at)?.[0] ?? at;
  const refusalFrom = (from: Refused['from']) => (refused?.from === from ? refusalText(labels, refused.refusal) : null);
  const picked = spaces?.find(({ id }) => id === asked);
  return {
    nodeOf,
    archiveLabel: text => label('ui.admin.spaces.archives.archiveFor', text),
    ask: space => {
      clear();
      setAsked(space);
      focusOn('confirmation');
    },
    confirmation: picked ? {
      asked: label('ui.admin.spaces.archives.asked', picked.text),
      consequences: [label('ui.admin.spaces.archives.consequence'), label('ui.admin.spaces.archives.kept')],
      go: label('ui.admin.spaces.archives.archiveFor', picked.text),
      confirm: () => decide('confirmation', picked.id, { key: 'ui.admin.spaces.archives.said.archived', text: picked.text }, () => api.archiveSpace(picked.id)),
      cancel: () => {
        clear();
        setAsked(null);
        focusOn(`archive:${picked.id}`);
      },
      refusal: refusalFrom('confirmation')
    } : null,
    archived: (read?.spaces ?? []).map(({ space, name, person, at }) => {
      const text = spaceText(space, name);
      return {
        space,
        text,
        trace: label('ui.admin.spaces.archives.trace', person, day(at)),
        restoreLabel: label('ui.admin.spaces.archives.restoreFor', text),
        restore: () => decide('list', space, { key: 'ui.admin.spaces.archives.said.restored', text }, () => api.restoreSpace(space))
      };
    }),
    empty: read?.spaces.length === 0 ? label('ui.admin.spaces.archives.none') : null,
    journal: (read?.decisions ?? []).map((decision, index, all) => ({
      key: String(all.length - index),
      what: label(`ui.admin.spaces.archives.journal.${decision.archived ? 'archived' : 'restored'}`, decision.space),
      trace: label('ui.admin.spaces.journal.trace', decision.person, day(decision.at))
    })),
    deciding,
    said: said ? label(said.key, said.text) : '',
    refusal: refusalFrom('list')
  };
}
