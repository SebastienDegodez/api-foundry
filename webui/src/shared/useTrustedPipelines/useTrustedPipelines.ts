// The ViewModel of the pipelines trusted with the contract of an API (EP-007), those of one API on its page or those of every API in the
// Administration: each with who added it, the form that authorises the one of a repository, the window that confirms a revocation, and the
// journal. Who may not read them sees nothing of the zone; who may not manage them is offered neither to add nor to revoke. Foundry reads
// the repository on GitHub: its refusal is written under the form, which stays filled, and tied to the field it is about.
import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { isNotTheirs } from '../application/personalTokens';
import type { ConfirmationViewModel } from '../ConfirmationWindow/ConfirmationWindow';
import type { TrustedPipeline, TrustedPipelines } from '../kernel/foundry';
import { refusalOf, refusalText, type Label, type Labels, type Refusal } from '../kernel/labels';
import { dayAndTime } from '../kernel/written';
import { useFocus, type FocusNode } from '../useFocus/useFocus';

export type TrustedPipelinesInput = {
  label: Label;
  labels: Labels;
  // Reads the pipelines; the same function for the same list.
  read: () => Promise<TrustedPipelines>;
  // Each answers the pipelines of that API alone.
  authorise: (api: string, repository: string) => Promise<TrustedPipelines>;
  revoke: (api: string, repository: string) => Promise<TrustedPipelines>;
  // The APIs one may be added for: that of the page alone, or those of the Administration, which offers the choice.
  apis: string[];
  // How many times something shown beside changed what they rest on, as the owner of an API: they are read again.
  changes?: number;
};

export type TrustedPipelinesViewModel = {
  label: Label;
  nodeOf: (...keys: string[]) => FocusNode;
  // Null when Foundry cannot read them: nothing is authorised nor revoked then.
  rows: { id: string; text: string; suspended: boolean; revoke: (() => void) | null; revokeName: string }[] | null;
  // Why they cannot be read.
  refusal: string | null;
  // What Foundry does, then what it did; empty before.
  said: string;
  // Null for who does not manage them.
  form: {
    api: string;
    chooseApi: (api: string) => void;
    repository: string;
    typeRepository: (repository: string) => void;
    // While Foundry asks GitHub, the fields keep what was asked, and the button does nothing more but keeps the focus.
    adding: boolean;
    ready: boolean;
    add: (event: FormEvent) => void;
    refusal: string | null;
    // Whether the refusal is about the repository typed.
    refused: boolean;
  } | null;
  confirmation: ConfirmationViewModel | null;
  journal: { key: string; what: string; trace: string }[];
};

const TITLE = 'title';
const REPOSITORY = 'repository';
const ABOUT_THE_REPOSITORY = new Set(['PipelineRepositoryNotBound', 'PipelineRepositoryNotReadable', 'PipelineAlreadyAuthorised', 'RepositoryLocationInvalid']);
const idOf = ({ api, repository }: TrustedPipeline) => `${api} ${repository}`;
const buttonOf = (pipeline: TrustedPipeline) => `revoke ${idOf(pipeline)}`;

export function useTrustedPipelines({ label, labels, read: readAll, authorise, revoke, apis, changes = 0 }: TrustedPipelinesInput): TrustedPipelinesViewModel | null {
  const { nodeOf, focusOn } = useFocus();
  const [read, setRead] = useState<TrustedPipelines | null>(null);
  const [unread, setUnread] = useState<Refusal | null>(null);
  const [chosen, setChosen] = useState('');
  const [typed, setTyped] = useState('');
  const [adding, setAdding] = useState(false);
  const [refused, setRefused] = useState<Refusal | null>(null);
  const [said, setSaid] = useState('');
  const [open, setOpen] = useState<TrustedPipeline | null>(null);
  const [revoking, setRevoking] = useState(false);
  const [kept, setKept] = useState<Refusal | null>(null);
  // The last reading or decision asked for: the answer of an older one is dropped.
  const scope = useRef(0);
  // While a decision is on its way: the list is read again after it anyway.
  const deciding = useRef(false);

  const reload = useCallback(() => {
    const mine = ++scope.current;
    return readAll().then(answer => {
      if (mine === scope.current) {
        setRead(answer);
        setUnread(null);
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        setRead(null);
        setUnread(refusalOf(error));
      }
    });
  }, [readAll]);
  useEffect(() => {
    void reload();
    return () => {
      scope.current++;
    };
  }, [reload]);
  useEffect(() => {
    if (changes > 0 && !deciding.current) {
      void reload();
    }
  }, [changes, reload]);
  if (read ? !read.readable : !unread || isNotTheirs(unread.reason)) {
    return null;
  }

  // One decision; the list is then read again, whatever the answer: in the Administration it holds more than the API decided on, and once
  // refused, someone else may have decided. The window and the form wait for it, so that the focus lands on what is there.
  const decide = (decision: Promise<TrustedPipelines>, done: () => void, notDone: (refusal: Refusal) => void) => {
    const mine = ++scope.current;
    deciding.current = true;
    setSaid('');
    decision.then(() => {
      if (mine === scope.current) {
        void reload().then(() => {
          if (mine + 1 === scope.current) {
            deciding.current = false;
            done();
            focusOn(TITLE);
          }
        });
      }
    }, (error: unknown) => {
      if (mine === scope.current) {
        deciding.current = false;
        notDone(refusalOf(error));
        void reload();
      }
    });
  };
  // One no longer offered, as an API deleted since, is chosen no more.
  const api = apis.includes(chosen) ? chosen : apis[0] ?? '';
  const ready = api !== '' && typed.trim() !== '';
  const add = (event: FormEvent) => {
    event.preventDefault();
    if (adding || !ready) {
      return;
    }
    const repository = typed.trim();
    setAdding(true);
    setRefused(null);
    decide(authorise(api, repository), () => {
      setTyped('');
      setAdding(false);
      setSaid(label('ui.pipelines.said.added', repository, api));
    }, refusal => {
      setAdding(false);
      setRefused(refusal);
      focusOn(ABOUT_THE_REPOSITORY.has(refusal.reason ?? '') ? REPOSITORY : 'add');
    });
  };
  const change = (made: () => void) => {
    made();
    setRefused(null);
    setSaid('');
  };
  const confirm = (pipeline: TrustedPipeline) => {
    if (revoking) {
      return;
    }
    setRevoking(true);
    setKept(null);
    decide(revoke(pipeline.api, pipeline.repository), () => {
      setOpen(null);
      setSaid(label('ui.pipelines.said.revoked', pipeline.repository, pipeline.api));
    }, refusal => {
      setRevoking(false);
      setKept(refusal);
    });
  };
  // The answer of an authorisation on its way is waited for before anything is revoked.
  const ask = (pipeline: TrustedPipeline) => {
    if (!adding) {
      setOpen(pipeline);
      setRevoking(false);
      setKept(null);
      setSaid('');
    }
  };
  const lineOf = (pipeline: TrustedPipeline) => [
    label('ui.pipelines.line', pipeline.forge, pipeline.repository, pipeline.api),
    pipeline.person === null ? label('ui.pipelines.line.byAnAdministrator') : label('ui.pipelines.line.by', pipeline.person),
    ...(pipeline.sdk ? [label('ui.pipelines.line.sdk')] : [])
  ].join(' · ');
  return {
    label,
    nodeOf,
    rows: read && read.pipelines.map(pipeline => ({
      id: idOf(pipeline), text: lineOf(pipeline), suspended: pipeline.suspended, revoke: read.manageable ? () => ask(pipeline) : null,
      revokeName: label('ui.pipelines.revoke.of', pipeline.repository, pipeline.api)
    })),
    refusal: unread && refusalText(labels, unread),
    said: adding ? label('ui.pipelines.adding') : said,
    form: read?.manageable ? {
      api,
      chooseApi: name => change(() => setChosen(name)),
      repository: typed,
      typeRepository: repository => change(() => setTyped(repository)),
      adding,
      ready,
      add,
      refusal: refused && refusalText(labels, refused),
      refused: ABOUT_THE_REPOSITORY.has(refused?.reason ?? '')
    } : null,
    confirmation: open && {
      title: label('ui.pipelines.revoke.title', open.repository),
      loss: label(open.sdk ? 'ui.pipelines.revoke.loss.sdk' : 'ui.pipelines.revoke.loss', open.repository, open.api),
      consequence: label(open.sdk ? 'ui.pipelines.revoke.consequence.sdk' : 'ui.pipelines.revoke.consequence'),
      cancelLabel: label('ui.pipelines.cancel'),
      deciding: revoking,
      refusal: kept && refusalText(labels, kept),
      confirm: () => confirm(open),
      cancel: () => {
        setOpen(null);
        focusOn(buttonOf(open), TITLE);
      }
    },
    journal: (read?.decisions ?? []).map((decision, index, all) => ({
      key: String(all.length - index),
      what: label(`ui.pipelines.journal.${decision.authorised ? 'authorised' : 'revoked'}`, decision.repository, decision.api),
      trace: label('ui.admin.spaces.journal.trace', decision.person, dayAndTime(decision.at)?.[0] ?? decision.at)
    }))
  };
}
