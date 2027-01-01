// The ViewModel of the Generate screen (PRD §19, Générer): what each kind of result needs (zone 2) and the protocols
// (zone 3, E1.11); a contract picked from a file or among the APIs imported in Microcks (zone 4), Gherkin scenarios
// each read against that contract before they are sent (zone 5, E1.3), the techniques (zone 6), the same run as a
// pipeline command (zone 7) and the generation of the proposal: from the scenarios when some are sent.
// Every API of Microcks is listed, each with its owner (API ownership rule): the filter shows the team's own first;
// another team's API is read only. « Contract from traffic » (zone 1, E2.4) consolidates an OpenAPI from the traffic
// of a flow without contract: previewed with its checks, then downloaded as previewed. An API the search of the top
// bar found (picked) is chosen as soon as Microcks listed it, among all its APIs.
// Zone 3 lists each API Microcks serves with its protocol, from the catalogue of the portal, five rows a page.
// A technique whose algorithm the team switched off is shown unchecked and not selectable (E1.12); while the algorithms
// are not read, every technique is offered.
// « Regenerate AI » sends the same generation asking the AI again about every gap instead of taking again what it
// already wrote (E1.7, 2nd sentence); the proposal created carries how to send it again, for the Review screen.
// The contract of an events API (AsyncAPI, E1.11) gets the examples of its messages, a GraphQL schema those of its queries
// and mutations, a .proto file those of the methods of its service, with the techniques that have a meaning for them, never from traffic, scenarios nor the AI: each step says why.
import { useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react';
import type {
  Catalogue,
  ContractOverview,
  ContractSource,
  ImportedApi,
  Proposal,
  TeamSettings,
  TrafficContractPreview
} from '../../shared/kernel/foundry';
import type { GenerateGateway } from '../application/GenerateGateway';
import { regeneration, type Regeneration } from '../../shared/application/aiRegeneration';
import { contractSummary } from '../application/contractSummary';
import { PROTOCOL_TECHNIQUES, asked, contractProtocol, stopped, techniqueRows, toKnow, toggled } from '../application/techniques';
import { needRows, protocolTable, type CatalogueReading } from '../application/generationNeeds';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/kernel/labels';
import { ALL, MINE, filtered, filters, ownership } from '../../shared/application/ownership';
import {
  accepted,
  attach,
  describeFile,
  refused,
  sent,
  type ScenarioEntry
} from '../application/scenarioFiles';
import {
  checkRows,
  downloadable,
  operationRows,
  toConfirmRows,
  unmatchedFlows,
  unreadRows
} from '../application/trafficContract';

export type GenerateViewModelInput = {
  api: GenerateGateway;
  labels: Labels;
  settings: TeamSettings | null;
  // The API the search of the top bar found: chosen as soon as Microcks listed it.
  picked?: { name: string; version: string } | null | undefined;
  onGenerated: (proposal: Proposal, regeneration: Regeneration | null) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

export type OperationRow = ReturnType<typeof operationRows>[number];

export type TrafficPreviewView = {
  title: string;
  algorithms: string;
  operations: OperationRow[];
  toConfirm: ReturnType<typeof toConfirmRows>;
  leftOut: string | null;
  unread: ReturnType<typeof unreadRows>;
  checks: ReturnType<typeof checkRows>;
  document: string;
};

export type ScenarioRow = { path: string; state: string; chosen: boolean; summary: string };

// Everything the view shows, ready to write: the view holds no logic.
export type GenerateViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  kind: string;
  chooseKind: (kind: string) => void;
  needs: ReturnType<typeof needRows>;
  protocols: ReturnType<typeof protocolTable>;
  // Turns the table of the APIs by step pages from the page shown.
  turnProtocolPage: (step: number) => void;
  traffic: {
    flow: string;
    flows: string[];
    noFlow: boolean;
    previewDisabled: boolean;
    preview: TrafficPreviewView | null;
    download: string | null;
    selectFlow: (flow: string) => void;
    previewContract: () => void;
  };
  actions: {
    // The API of the contract chosen; null for a contract file, which Foundry reads.
    api: string | null;
    regenerateDisabled: boolean;
    regenerateTitle: string;
    generateDisabled: boolean;
    generateTitle: string;
    generate: () => void;
    regenerate: () => void;
  };
  contract: {
    filter: string;
    filters: { value: string; text: string }[];
    chooseFilter: (filter: string) => void;
    apis: { value: string; text: string }[];
    chosenIndex: string;
    chooseApi: (index: string) => void;
    noneShown: boolean;
    // The note under the list: « common » for an API without owner, « other » for another team's or an unknown owner's.
    ownership: { tone: 'common' | 'other'; title: string } | null;
    microcksStatus: string;
    overview: string;
    // Where the examples of a contract that is not REST come from; null for a REST one.
    origin: string | null;
    fileInputKey: number;
    loadFile: (file: File | null) => void;
  };
  scenarios: {
    rows: ScenarioRow[];
    ready: boolean;
    // Why no scenario is taken: the contract describes no call of REST; null when they are.
    unavailable: string | null;
    hint: 'chooseContract' | 'techniques' | null;
    inputKey: number;
    attach: (files: File[]) => void;
    toggle: (path: string) => void;
  };
  techniques: {
    // off says the team stopped it, closed and unchecked.
    items: { code: string; label: string; checked: boolean; off: string | null }[];
    toggle: (code: string) => void;
    // What is not generated for a contract that is not REST, and why, and what the mock does; nothing for a REST contract.
    toKnow: string[];
    toKnowLabel: string;
    valueSources: string;
    seed: string;
  };
  pipelineCommand: string;
};

// The contract a generation reads: the API chosen in Microcks, else the file loaded.
const contractSource = (imported: ImportedApi | null, file: File | null): ContractSource | null =>
  imported ? { kind: 'imported', name: imported.name, version: imported.version } : file ? { kind: 'file', file } : null;

export const useGenerateViewModel = ({ api, labels, settings, picked, onGenerated, onRefusal }: GenerateViewModelInput): GenerateViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onGenerated, onRefusal });
  useLayoutEffect(() => {
    notify.current = { onGenerated, onRefusal };
  }, [onGenerated, onRefusal]);
  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const [contractFile, setContractFile] = useState<File | null>(null);
  const [fileInputKey, setFileInputKey] = useState(0);
  const [microcksApis, setMicrocksApis] = useState<ImportedApi[]>([]);
  const [microcksRefusal, setMicrocksRefusal] = useState<Refusal | null>(null);
  const [catalogue, setCatalogue] = useState<CatalogueReading>({ state: 'reading' });
  const [protocolPage, setProtocolPage] = useState(0);
  const [chosenApi, setChosenApi] = useState<ImportedApi | null>(null);
  const [chosenIndex, setChosenIndex] = useState('');
  const [filter, setFilter] = useState(MINE);
  const [described, setDescribed] = useState<ContractOverview | null>(null);
  const [ready, setReady] = useState(false);
  const [chosenTechniques, setChosenTechniques] = useState(PROTOCOL_TECHNIQUES);
  // The techniques the team stopped.
  const [off, setOff] = useState<string[]>([]);
  const [kind, setKind] = useState('contract-examples');
  const [flows, setFlows] = useState<string[]>([]);
  const [flowsRead, setFlowsRead] = useState(false);
  const [flow, setFlow] = useState('');
  const [trafficPreview, setTrafficPreview] = useState<TrafficContractPreview | null>(null);
  const [scenarioFiles, setScenarioFiles] = useState<ScenarioEntry[]>([]);
  const [featuresInputKey, setFeaturesInputKey] = useState(0);
  const [generating, setGenerating] = useState(false);
  const generatingNow = useRef(false);
  const scenarioNow = useRef<ScenarioEntry[]>([]);
  const checks = useRef(0);
  // Each choice of contract bumps it: the answer of an earlier one is dropped.
  const inspection = useRef(0);
  const previewing = useRef(0);
  const flowsAsked = useRef(false);

  const putFiles = (next: ScenarioEntry[]) => {
    scenarioNow.current = next;
    setScenarioFiles(next);
  };

  const shownApis = useMemo(() => filtered(microcksApis, filter), [microcksApis, filter]);
  const chosenOwnership = chosenApi ? ownership(label, chosenApi) : null;
  const changeable = !chosenApi || chosenApi.changeable;
  const protocol = contractProtocol(chosenApi ?? described);
  const notRest = protocol !== 'rest';
  // The files stay attached for the next REST contract: another takes none.
  const scenariosSent = notRest ? [] : sent(scenarioFiles);
  const checking = !notRest && scenarioFiles.some(entry => entry.state === 'checking');
  const source = contractSource(chosenApi, contractFile);
  const techniques = chosenTechniques[protocol];
  const techniqueCodes = asked(techniques, off);

  // Each check carries its own number: only the answer of the latest check of a file replaces it, never one sent for
  // an earlier contract.
  async function checkScenarioFile(entry: ScenarioEntry, against: ContractSource) {
    let checked: ScenarioEntry;
    try {
      checked = {
        ...accepted(entry, await api.checkScenarioFile(against, { file: entry.file, path: entry.path }))
      };
    } catch (error) {
      checked = { ...refused(entry, refusalOf(error)) };
    }
    putFiles(scenarioNow.current.map(current => (current.check === entry.check ? checked : current)));
  }

  function startChecks(entries: ScenarioEntry[], against: ContractSource | null) {
    const numbered = entries.map(entry => (entry.state === 'checking' ? { ...entry, check: ++checks.current } : entry));
    putFiles(numbered);
    if (against) {
      numbered.filter(entry => entry.state === 'checking').forEach(entry => void checkScenarioFile(entry, against));
    }
  }

  function describe(contract: ContractOverview, against: ContractSource) {
    setDescribed(contract);
    setReady(true);
    notify.current.onRefusal(null);
    if (contractProtocol(contract) !== 'rest') {
      return;
    }
    startChecks(
      scenarioNow.current.map(entry => (entry.reason === 'TooManyScenarioFiles' ? entry : { ...entry, state: 'checking' as const })),
      against
    );
  }

  function failed(error: unknown) {
    setDescribed(null);
    refuse(error);
  }

  function loadFile(file: File | null) {
    const mine = ++inspection.current;
    setReady(false);
    setChosenApi(null);
    setChosenIndex('');
    setContractFile(file);
    if (!file) {
      setDescribed(null);
      return;
    }
    api.inspectContractFile(file).then(
      contract => mine === inspection.current && describe(contract, { kind: 'file', file }),
      (error: unknown) => mine === inspection.current && failed(error)
    );
  }

  function chooseApiAmong(index: string, among: ImportedApi[]) {
    const mine = ++inspection.current;
    setReady(false);
    setChosenIndex(index);
    const chosen = among[Number(index)] ?? null;
    if (index === '' || !chosen) {
      setChosenApi(null);
      setDescribed(null);
      return;
    }
    setChosenApi(chosen);
    setFileInputKey(key => key + 1);
    setContractFile(null);
    if (chosen.common) {
      setDescribed(null);
      return;
    }
    api.inspectImportedContract(chosen.name, chosen.version).then(
      contract => mine === inspection.current && describe(contract, { kind: 'imported', name: chosen.name, version: chosen.version }),
      (error: unknown) => mine === inspection.current && failed(error)
    );
  }

  function chooseFilter(next: string) {
    setFilter(next);
    chooseApiAmong('', filtered(microcksApis, next));
  }

  function attachScenarioFiles(files: File[]) {
    setFeaturesInputKey(key => key + 1);
    startChecks(attach(scenarioNow.current, files), source);
  }

  function toggleScenario(path: string) {
    putFiles(scenarioNow.current.map(entry => (entry.path === path ? { ...entry, chosen: !entry.chosen } : entry)));
  }

  // Both buttons wait for the answer: a double click never sends two generations, nor pays the AI twice.
  async function generate(regenerateAi: boolean) {
    if (generatingNow.current || !source) {
      return;
    }
    generatingNow.current = true;
    setGenerating(true);
    try {
      if (scenariosSent.length > 0) {
        const created = await api.generateFromScenarios(
          source,
          scenariosSent.map(entry => ({ file: entry.file, path: entry.path }))
        );
        notify.current.onGenerated(created.proposal, null);
        return;
      }
      const send = (again: boolean) => api.generate(source, techniqueCodes, again);
      const created = await send(regenerateAi);
      notify.current.onGenerated(created, notRest ? null : regeneration(created.proposalId, send));
    } catch (error) {
      refuse(error);
    } finally {
      generatingNow.current = false;
      setGenerating(false);
    }
  }

  // Each kind is a card holding a radio named by the title of the card.
  async function chooseKind(chosen: string) {
    if (kind === chosen && (chosen !== 'traffic-contract' || flowsRead)) {
      return;
    }
    setKind(chosen);
    // The radio and its card both call: bindings are asked once while the answer is awaited.
    if (chosen !== 'traffic-contract' || flowsRead || flowsAsked.current) {
      return;
    }
    flowsAsked.current = true;
    try {
      setFlows(unmatchedFlows(await api.trafficBindings()));
      setFlowsRead(true);
    } catch (error) {
      flowsAsked.current = false;
      refuse(error);
    }
  }

  async function previewTrafficContract() {
    const mine = ++previewing.current;
    setTrafficPreview(null);
    try {
      const previewed = await api.previewTrafficContract(flow);
      if (mine !== previewing.current) {
        return;
      }
      setTrafficPreview(previewed);
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === previewing.current) {
        refuse(error);
      }
    }
  }

  const labelsRead = Object.keys(labels).length > 0;
  // Its own status line, never the refusal line: a Microcks that does not answer leaves the file usable and hides no
  // other message.
  useEffect(() => {
    if (!labelsRead) {
      return;
    }
    let current = true;
    api.microcksApis(true).then(
      listed => {
        if (current) {
          setMicrocksApis(listed);
          setMicrocksRefusal(null);
        }
      },
      (error: unknown) => {
        if (current) {
          setMicrocksRefusal(refusalOf(error));
        }
      }
    );
    return () => {
      current = false;
    };
  }, [api, labelsRead]);

  // Said as soon as the screen opens; unread, the techniques stay as they are.
  useEffect(() => {
    if (!labelsRead) {
      return;
    }
    let current = true;
    api.algorithms().then(read => current && setOff(stopped(read.algorithms))).catch(() => undefined);
    return () => {
      current = false;
    };
  }, [api, labelsRead]);

  // Every team's APIs: the table says what each protocol holds in Microcks, not what the person may change.
  useEffect(() => {
    if (!labelsRead) {
      return;
    }
    let current = true;
    api.catalogue({ scope: 'all', protocol: null }).then(
      (read: Catalogue) => {
        if (current) {
          setCatalogue({ state: 'read', catalogue: read });
        }
      },
      () => {
        if (current) {
          setCatalogue({ state: 'unread' });
        }
      }
    );
    return () => {
      current = false;
    };
  }, [api, labelsRead]);

  const handled = useRef<object | null>(null);
  useEffect(() => {
    if (!picked || picked === handled.current || microcksApis.length === 0) {
      return;
    }
    handled.current = picked;
    const among = filtered(microcksApis, ALL);
    const index = among.findIndex(found => found.name === picked.name && found.version === picked.version);
    if (index >= 0) {
      setKind('contract-examples');
      setFilter(ALL);
      chooseApiAmong(String(index), among);
    }
  }, [picked, microcksApis]);

  const preview = trafficPreview;
  const needs = useMemo(() => needRows(label), [label]);
  const protocols = useMemo(() => protocolTable(label, catalogue, protocolPage), [label, catalogue, protocolPage]);
  const turnProtocolPage = (step: number) => setProtocolPage(protocols.page + step);
  const ownershipTitle = chosenOwnership?.title ?? '';

  return {
    label,
    kind,
    chooseKind: next => void chooseKind(next),
    needs,
    protocols,
    turnProtocolPage,
    traffic: {
      flow,
      flows,
      noFlow: flowsRead && flows.length === 0,
      previewDisabled: !flow,
      preview: preview
        ? {
            title: label('ui.trafficContract.file', preview.file),
            algorithms: label('ui.trafficContract.algorithms', preview.contract.algorithms.join(', ')),
            operations: operationRows(label, preview.contract),
            toConfirm: toConfirmRows(label, preview.contract),
            leftOut: preview.contract.leftOut > 0 ? label('ui.trafficContract.leftOut', preview.contract.leftOut) : null,
            unread: unreadRows(label, preview.contract),
            checks: checkRows(label, preview.checks),
            document: preview.contract.document
          }
        : null,
      download: preview && downloadable(preview) ? api.trafficContractFile(preview.contract.flow, preview.digest) : null,
      selectFlow: next => {
        previewing.current++;
        setFlow(next);
        setTrafficPreview(null);
      },
      previewContract: () => void previewTrafficContract()
    },
    actions: {
      api: chosenApi?.name ?? null,
      regenerateDisabled: !ready || !changeable || checking || generating || scenariosSent.length > 0 || notRest,
      regenerateTitle: !changeable ? ownershipTitle : label(notRest ? `ui.generate.${protocol}.noAi` : 'ui.generate.regenerateAi.hint'),
      generateDisabled: !ready || !changeable || checking || generating || (notRest && techniqueCodes.length === 0),
      generateTitle: changeable ? '' : ownershipTitle,
      generate: () => void generate(false),
      regenerate: () => void generate(true)
    },
    contract: {
      filter,
      filters: filters(label, microcksApis),
      chooseFilter,
      apis: shownApis.map((imported, index) => {
        const owned = ownership(label, imported);
        return { value: String(index), text: [`${imported.name} ${imported.version}`, contractProtocol(imported) === 'rest' ? '' : label(`ui.generate.api.${contractProtocol(imported)}`), owned.chip].filter(Boolean).join(' · ') };
      }),
      chosenIndex,
      chooseApi: index => chooseApiAmong(index, shownApis),
      noneShown: microcksApis.length > 0 && shownApis.length === 0,
      ownership:
        chosenOwnership && chosenOwnership.kind !== 'own'
          ? { tone: chosenOwnership.kind === 'common' ? 'common' : 'other', title: chosenOwnership.title }
          : null,
      microcksStatus: microcksRefusal === null ? '' : refusalText(labels, microcksRefusal) || label('ui.microcks.unavailable'),
      overview: contractSummary(label, described),
      origin: notRest ? label(`ui.generate.${protocol}.origin`) : null,
      fileInputKey,
      loadFile
    },
    scenarios: {
      unavailable: notRest ? label(`ui.generate.${protocol}.noScenario`) : null,
      rows: (notRest ? [] : scenarioFiles).map(entry => ({
        path: entry.path, state: entry.state, chosen: entry.chosen, summary: describeFile(label, entry)
      })),
      ready: ready && !notRest,
      hint: notRest ? null : !ready ? 'chooseContract' : scenariosSent.length > 0 ? 'techniques' : null,
      inputKey: featuresInputKey,
      attach: attachScenarioFiles,
      toggle: toggleScenario
    },
    techniques: {
      items: techniqueRows(label, techniques, off),
      toggle: code => setChosenTechniques(current => ({ ...current, [protocol]: toggled(current[protocol], code) })),
      toKnow: toKnow(label, protocol),
      toKnowLabel: notRest ? label(`ui.generate.${protocol}.leftOut`) : '',
      valueSources: label(notRest ? `ui.generate.${protocol}.valueSources` : 'ui.generate.valueSources.order'),
      seed: settings?.seed ?? '—'
    },
    pipelineCommand: [
      'foundry generate',
      `  --contract ${chosenApi ? `microcks:"${chosenApi.name}:${chosenApi.version}"` : (contractFile?.name ?? '<file>')}`,
      ...techniqueCodes.map(code => `  --technique ${code}`),
      '  --out zip'
    ].join(' \\\n')
  };
};
