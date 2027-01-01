// The ViewModel of the Sources screen (PRD §19, Sources), zone by zone: the traffic listener with its protocols, the team
// token masked, the body attributes it reads, its reception report and the candidate examples each API received (3; E2.1,
// E2.2, E2.3, E2.7), the configuration of a standard Collector (4), the import of a HAR file a browser recorded (3; E2.17),
// and the repositories of the team space with the access Foundry has to them (5; E5.3, §11 Isolation). The contracts and
// the path patterns (2) have their own ViewModels. Every figure comes from the HTTP resources.
// Every answer is dropped when the API changes or the screen ends before it comes, and each read has its own counter (the
// listener read again after a HAR import is not overtaken by an older one). An import answered after another file was
// chosen is not shown as the report of that file, but the traffic is read again: Foundry holds what it added. Opening the
// candidates of an API targets the API of the row clicked, once at a time.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { FormEvent } from 'react';
import type { CandidateApi, HarReport, Repository, ReviewedProposal, TrafficCandidates, TrafficListener } from '../../shared/kernel/foundry';
import type { SourcesGateway } from '../application/SourcesGateway';
import { forgeName } from '../../shared/application/forge';
import { repositoryOption } from '../../shared/kernel/repository';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/kernel/labels';
import { MINE, filtered, filters, ownership } from '../../shared/application/ownership';
import { aliases, candidatesText, collectorConfiguration, harReport, lacksBody, receptionReport, receptionStatus, unreadCallsText } from '../application/sources';

export type SourcesViewModelInput = {
  api: SourcesGateway;
  labels: Labels;
  // The proposal of the candidates opened: the screen leaves for its review.
  onOpened: (proposal: ReviewedProposal) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

export type SourcesViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  listener: {
    status: { kind: string; text: string };
    protocols: { key: string; name: string; address: string; received: boolean }[];
    token: string;
    aliases: { key: string; name: string; separator: string }[];
    report: string;
  };
  har: {
    submit: (event: FormEvent) => void;
    choose: (file: File | null) => void;
    fileName: string;
    submitText: string;
    submitDisabled: boolean;
    report: string | null;
  };
  // Once the candidates are read.
  candidates: {
    filter: string;
    setFilter: (filter: string) => void;
    options: { value: string; text: string }[];
    rows: {
      key: string;
      api: string;
      apiName: string;
      count: string;
      ownership: { tone: 'common' | 'other'; title: string; chip: string } | null;
      // The calls that give no example, and what the service must send when it left a body out.
      unread: {
        title: string;
        reasons: { key: string; text: string }[];
        correction: { text: string; address: string; help: string; newWindow: string } | null;
      } | null;
      open: { title: string; ariaLabel: string; disabled: boolean; run: () => void } | null;
    }[];
    empty: string | null;
  } | null;
  collector: string;
  // Once the team folder is read.
  repositories: { key: string; provider: string; name: string }[] | null;
};

export const useSourcesViewModel = ({ api, labels, onOpened, onRefusal }: SourcesViewModelInput): SourcesViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onOpened, onRefusal });
  // Written during the commit, before any answer or click reads it (handlers read it too: no useEffectEvent).
  useLayoutEffect(() => {
    notify.current = { onOpened, onRefusal };
  }, [onOpened, onRefusal]);

  const [listener, setListener] = useState<TrafficListener | null>(null);
  const [candidates, setCandidates] = useState<TrafficCandidates | null>(null);
  const [repositories, setRepositories] = useState<Repository[] | null>(null);
  const [filter, setFilter] = useState(MINE);
  const [harFile, setHarFile] = useState<File | null>(null);
  const [harImporting, setHarImporting] = useState(false);
  const [harImported, setHarImported] = useState<HarReport | null>(null);
  const [opening, setOpening] = useState<string | null>(null);

  // The screen of one API: a new API, or the end of the screen, closes it.
  const scope = useRef(0);
  // Each read has its own counter: only the latest question about it shows its answer.
  const asking = useRef({ listener: 0, candidates: 0, repositories: 0 });
  // The file chosen: choosing another one drops the report of an import still on its way.
  const picking = useRef(0);
  const importing = useRef(false);
  const openingNow = useRef<string | null>(null);
  const now = useRef({ harFile });
  useLayoutEffect(() => {
    now.current = { harFile };
  }, [harFile]);

  const read = useCallback(<T,>(zone: keyof typeof asking.current, ask: () => Promise<T>, apply: (answer: T) => void) => {
    const mine = scope.current;
    const turn = ++asking.current[zone];
    const current = () => mine === scope.current && turn === asking.current[zone];
    ask().then(
      answer => current() && apply(answer),
      (error: unknown) => current() && notify.current.onRefusal(refusalOf(error))
    );
  }, []);

  const load = useCallback(() => {
    read('listener', () => api.trafficListener(), setListener);
    read('candidates', () => api.trafficCandidates(), setCandidates);
  }, [api, read]);

  useEffect(() => {
    const mine = ++scope.current;
    asking.current = { listener: 0, candidates: 0, repositories: 0 };
    picking.current++;
    importing.current = false;
    openingNow.current = null;
    setListener(null);
    setCandidates(null);
    setRepositories(null);
    setFilter(MINE);
    setHarFile(null);
    setHarImporting(false);
    setHarImported(null);
    setOpening(null);
    read('repositories', async () => (await api.teamFolder()).repositories, setRepositories);
    load();
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
    };
  }, [api, load, read]);

  const open = async (candidate: Pick<CandidateApi, 'apiName' | 'apiVersion'>) => {
    if (openingNow.current !== null) {
      return;
    }
    const key = `${candidate.apiName} ${candidate.apiVersion}`;
    openingNow.current = key;
    setOpening(key);
    const mine = scope.current;
    try {
      const proposal = await api.openTrafficCandidates(candidate.apiName, candidate.apiVersion);
      if (mine === scope.current) {
        notify.current.onRefusal(null);
        notify.current.onOpened(proposal);
      }
    } catch (error) {
      if (mine === scope.current) {
        notify.current.onRefusal(refusalOf(error));
      }
    } finally {
      if (mine === scope.current) {
        openingNow.current = null;
        setOpening(null);
      }
    }
  };

  const importFile = async (event: FormEvent) => {
    event.preventDefault();
    const file = now.current.harFile;
    if (!file || importing.current) {
      return;
    }
    importing.current = true;
    setHarImporting(true);
    setHarImported(null);
    const mine = scope.current;
    const picked = picking.current;
    try {
      const report = await api.importHar(file);
      if (mine !== scope.current) {
        return;
      }
      if (picked === picking.current) {
        setHarImported(report);
        notify.current.onRefusal(null);
      }
      load();
    } catch (error) {
      if (mine === scope.current && picked === picking.current) {
        notify.current.onRefusal(refusalOf(error));
      }
    } finally {
      if (mine === scope.current) {
        importing.current = false;
        setHarImporting(false);
      }
    }
  };

  const choose = (file: File | null) => {
    picking.current++;
    setHarFile(file);
    setHarImported(null);
  };

  const apis = candidates?.apis ?? [];
  const options = filters(label, apis);
  // The default filter until the person picks another that the candidates still offer.
  const chosenFilter = options.some(option => option.value === filter) ? filter : MINE;
  return {
    label,
    listener: {
      status: receptionStatus(label, listener),
      protocols: (listener?.protocols ?? []).map(protocol => ({
        key: protocol.name,
        name: label(`ui.sources.protocol.${protocol.name}`),
        address: protocol.address,
        received: protocol.received
      })),
      token: listener?.maskedToken ?? label('ui.sources.noToken'),
      aliases: (listener ? aliases(listener) : []).map((name, index) => ({ key: name, name, separator: index > 0 ? ', ' : '' })),
      report: listener ? receptionReport(label, listener) : '—'
    },
    har: {
      submit: event => void importFile(event),
      choose,
      fileName: harFile?.name ?? label('ui.sources.har.none'),
      submitText: label(harImporting ? 'ui.sources.har.importing' : 'ui.sources.har.import'),
      submitDisabled: !harFile || harImporting,
      report: harImported ? harReport(label, harImported) : null
    },
    candidates: candidates ? {
      filter: chosenFilter,
      setFilter,
      options,
      rows: filtered(apis, chosenFilter).map(candidate => {
        const owned = ownership(label, candidate);
        const name = `${candidate.apiName} ${candidate.apiVersion}`;
        return {
          key: name,
          api: name,
          apiName: candidate.apiName,
          count: candidatesText(label, candidate),
          ownership: owned.chip
            ? { tone: owned.kind === 'common' ? 'common' : 'other', title: owned.title, chip: owned.chip }
            : null,
          unread: candidate.unread.length > 0 ? {
            title: label('ui.sources.unread', name),
            reasons: candidate.unread.map(unread => ({ key: unread.reason, text: unreadCallsText(label, unread) })),
            correction: lacksBody(candidate.unread) ? {
              text: label('ui.sources.unread.attributes'),
              address: label('ui.sources.unread.help.address'),
              help: label('ui.sources.unread.help'),
              newWindow: label('ui.sources.unread.help.newWindow')
            } : null
          } : null,
          // Nothing to open without a candidate.
          open: candidate.candidates === 0 ? null : {
            title: owned.kind === 'other' || owned.kind === 'unknown' ? owned.title : '',
            ariaLabel: label('ui.sources.openCandidatesOf', name),
            disabled: opening !== null || !candidate.changeable,
            run: () => void open(candidate)
          }
        };
      }),
      empty: filtered(apis, chosenFilter).length > 0 ? null
        : label(apis.length > 0 ? 'ui.ownership.none' : 'ui.sources.noCandidate')
    } : null,
    collector: collectorConfiguration(listener?.endpoint ?? ''),
    repositories: repositories && repositories.map(repository => ({
      key: repositoryOption(repository), provider: forgeName(repository.forge), name: repository.name
    }))
  };
};
