// The ViewModel of the Workflows screen (PRD §19, Workflows), zone by zone: the header and its three ways to build (1), the
// documents built, each with what it is built from, its steps and its status (2), the workflow chosen, each step with its
// operation, example, the identifiers it gives and takes and its success criteria, or why it is flagged (3; E3.1 to E3.4),
// and the correlation of the traffic (4; §14 H9). « Build from Gherkin » sends the contract and the feature files, optional;
// « Build from traffic » the contract and the correlation of zone 4; « Complete an Arazzo » the contract and an existing
// Arazzo document (E3.8), whose new examples become a proposal for the Review. A workflow is previewed with the checks of
// E1.10, then downloaded as previewed: Foundry builds it again and refuses a document that changed (E3.7).
//
// Only one question runs at a time: while it does, the ways to build, their files and the correlation are disabled, so the
// answer of the one that creates a proposal (« Complete an Arazzo ») is never overtaken by another. Every answer ends with
// the screen (or the API): it is dropped when it is no longer the one the screen waits for. A file is downloaded with the
// uploads of the preview shown, never with files picked since, and a refusal of a download is shown only while the workflow
// it was asked for is still the one shown.
import { useCallback, useLayoutEffect, useRef, useState } from 'react';
import type {
  ArazzoCompletion, BuiltFile, GherkinWorkflowSources, ReviewedProposal, ScenarioWorkflow,
  ScenarioWorkflowsPreview, TrafficWorkflowSources, TrafficWorkflowsPreview
} from '../../shared/kernel/foundry';
import type { FoundryApi } from '../../shared/infrastructure/FoundryApi';
import { useOnChange } from '../../shared/useOnChange/useOnChange';
import { labelOf, refusalOf, type Labels, type Refusal } from '../../shared/application/labels';
import { pathOf } from '../../shared/application/scenarioFiles';
import {
  CORRELATION_HEADER, checkRows, completionRows, completionSteps, completionUnread, delivery, documentRows, linksProposal, stepRows,
  trafficKey, trafficRows, trafficWorkflow, unreadRows, validated, variantRows, type DocumentRow, type LinksProposal, type StepRow
} from '../application/workflows';

export type WorkflowsViewModelInput = {
  api: FoundryApi;
  labels: Labels;
  // The proposal of the new examples of an Arazzo: the screen leaves for its review.
  onOpened: (proposal: ReviewedProposal) => void;
  // A file Foundry built, saved as it is under the name it gave.
  saveFile: (text: string, name: string, type: string) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

type Panel = 'gherkin' | 'arazzo' | 'traffic';
type Working = Panel | 'download';

export type Way = { key: Panel; id: string; recommended: boolean; text: string; expanded: boolean; disabled: boolean; toggle: () => void };

// The links deduced from traffic that the workflows chain, proposed to the contract (E3.7), and their download.
export type LinksSection = LinksProposal & { title: string; download: { disabled: boolean; run: () => void } };

export type BuiltPreview = {
  expanded: boolean;
  toggle: () => void;
  download: { disabled: boolean; run: () => void };
  // What previewing shows: the file with its checks and its document, and the links proposed to the contract.
  shown: {
    title: string;
    checks: ReturnType<typeof checkRows>;
    document: string;
    links: LinksSection | null;
  } | null;
};

export type WorkflowDetail = {
  title: string;
  validated: boolean;
  needsReview: boolean;
  steps: StepRow[];
  variants: string[];
  outcome:
    | { kind: 'completion'; review: { run: () => void } | null }
    | { kind: 'built'; preview: BuiltPreview }
    | { kind: 'not-built' };
};

export type WorkflowsViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  ways: Way[];
  gherkin: {
    contract: { disabled: boolean; choose: (file: File | null) => void };
    features: { disabled: boolean; choose: (files: File[]) => void };
    build: { disabled: boolean; run: () => void };
  } | null;
  arazzo: {
    contract: { disabled: boolean; choose: (file: File | null) => void };
    document: { disabled: boolean; choose: (file: File | null) => void };
    complete: { disabled: boolean; run: () => void };
  } | null;
  traffic: {
    contract: { disabled: boolean; choose: (file: File | null) => void };
    build: { disabled: boolean; run: () => void };
  } | null;
  documents: (DocumentRow & { choose: () => void })[];
  unread: string[];
  detail: WorkflowDetail | null;
  correlation: {
    placeholder: string;
    header: { value: string; disabled: boolean; set: (value: string) => void };
    traceFallback: { checked: boolean; disabled: boolean; set: (checked: boolean) => void };
  };
};

const YAML = 'application/yaml';

export const useWorkflowsViewModel = ({ api, labels, onOpened, saveFile, onRefusal }: WorkflowsViewModelInput): WorkflowsViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onOpened, saveFile, onRefusal });
  useLayoutEffect(() => {
    notify.current = { onOpened, saveFile, onRefusal };
  }, [onOpened, saveFile, onRefusal]);
  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const [panel, setPanel] = useState<Panel | null>(null);
  const [working, setWorking] = useState<Working | null>(null);
  const [gherkinContract, setGherkinContract] = useState<File | null>(null);
  const [features, setFeatures] = useState<File[]>([]);
  const [arazzoContract, setArazzoContract] = useState<File | null>(null);
  const [arazzoDocument, setArazzoDocument] = useState<File | null>(null);
  const [trafficContract, setTrafficContract] = useState<File | null>(null);
  const [header, setHeader] = useState(CORRELATION_HEADER);
  const [traceFallback, setTraceFallback] = useState(true);
  // What was built, with the uploads it was built from: a download sends those, not the files picked since.
  const [scenario, setScenario] = useState<{ preview: ScenarioWorkflowsPreview; sources: GherkinWorkflowSources } | null>(null);
  const [journeys, setJourneys] = useState<{ preview: TrafficWorkflowsPreview; sources: TrafficWorkflowSources } | null>(null);
  const [completion, setCompletion] = useState<ArazzoCompletion | null>(null);
  const [chosen, setChosen] = useState('');
  const [previewed, setPreviewed] = useState(false);

  // The screen of one API: a change of API, or the end of the screen, drops every answer still on its way.
  const scope = useRef(0);
  // What is asked now, so that a second click never asks again.
  const running = useRef<Working | null>(null);
  // What the screen shows changes with each choice and each answer: a refusal of a download belongs to the one it was asked in.
  const shown = useRef(0);

  // A new API opens the screen again, from the very render that shows it.
  useOnChange([api], () => {
    setPanel(null);
    setWorking(null);
    setGherkinContract(null);
    setFeatures([]);
    setArazzoContract(null);
    setArazzoDocument(null);
    setTrafficContract(null);
    setHeader(CORRELATION_HEADER);
    setTraceFallback(true);
    setScenario(null);
    setJourneys(null);
    setCompletion(null);
    setChosen('');
    setPreviewed(false);
  });

  // Closed during the commit of a new API, before any answer of the previous one can be read as current.
  useLayoutEffect(() => {
    scope.current++;
    running.current = null;
    shown.current++;
    return () => {
      scope.current++;
    };
  }, [api]);

  // One question at a time; its answer is shown only while the screen is still the one that asked.
  async function ask<T>(kind: Working, question: () => Promise<T>, show: (answer: T) => void): Promise<void> {
    if (running.current !== null) {
      return;
    }
    running.current = kind;
    setWorking(kind);
    const mine = scope.current;
    try {
      const answer = await question();
      if (mine === scope.current) {
        shown.current++;
        show(answer);
        notify.current.onRefusal(null);
      }
    } catch (error) {
      if (mine === scope.current) {
        refuse(error);
      }
    } finally {
      if (mine === scope.current) {
        running.current = null;
        setWorking(null);
      }
    }
  }

  // The panels open one at a time; a panel closed forgets its files, the preview it built keeps the uploads it needs.
  function forgetFiles() {
    setGherkinContract(null);
    setFeatures([]);
    setArazzoContract(null);
    setArazzoDocument(null);
    setTrafficContract(null);
  }

  function toggle(kind: Panel) {
    setPanel(panel === kind ? null : kind);
    forgetFiles();
  }

  // What a build leaves: the first workflow shown, its preview closed, the panel closed.
  function startAt(first: string | undefined) {
    setChosen(first ?? '');
    setPreviewed(false);
    setPanel(null);
    forgetFiles();
  }

  function build() {
    if (!gherkinContract) {
      return;
    }
    const sources = { contract: gherkinContract, features: features.map(file => ({ file, path: pathOf(file) })) };
    void ask('gherkin', () => api.previewScenarioWorkflows(sources), preview => {
      setScenario({ preview, sources });
      setCompletion(null);
      startAt(preview.workflows.workflows[0]?.workflowId);
    });
  }

  function buildFromTraffic() {
    if (!trafficContract) {
      return;
    }
    const sources = { contract: trafficContract, correlation: { header: header.trim() || CORRELATION_HEADER, traceFallback } };
    void ask('traffic', () => api.previewTrafficWorkflows(sources), preview => {
      setJourneys({ preview, sources });
      setCompletion(null);
      const first = preview.workflows.workflows[0]?.workflow.workflowId;
      if (first) {
        startAt(trafficKey(first));
      } else {
        // No journey read: the workflow shown stays chosen.
        setPreviewed(false);
        setPanel(null);
        forgetFiles();
      }
    });
  }

  function complete() {
    if (!arazzoContract || !arazzoDocument) {
      return;
    }
    void ask('arazzo', () => api.completeArazzo(arazzoContract, arazzoDocument), answer => {
      setCompletion(answer);
      setScenario(null);
      setJourneys(null);
      startAt(answer.examples.workflows[0]?.workflowId);
    });
  }

  // A file Foundry builds again from the uploads previewed; saved as it comes. Its refusal (a document that changed since)
  // names its workflow, so it is shown even after another workflow was chosen; only the clearing waits for the same
  // workflow to be shown.
  async function download(question: () => Promise<BuiltFile>) {
    if (running.current !== null) {
      return;
    }
    running.current = 'download';
    setWorking('download');
    const mine = scope.current;
    const target = shown.current;
    try {
      const file = await question();
      notify.current.saveFile(file.text, file.name, YAML);
      if (mine === scope.current && target === shown.current) {
        notify.current.onRefusal(null);
      }
    } catch (error) {
      if (mine === scope.current) {
        refuse(error);
      }
    } finally {
      if (mine === scope.current) {
        running.current = null;
        setWorking(null);
      }
    }
  }

  function choose(key: string) {
    shown.current++;
    setChosen(key);
    setPreviewed(false);
  }

  const busy = working !== null;
  const documents = completion
    ? completionRows(label, completion, chosen)
    : [...documentRows(label, scenario?.preview, chosen), ...trafficRows(label, journeys?.preview, chosen)];
  const journey = completion ? null : trafficWorkflow(journeys?.preview, chosen);
  const arazzoWorkflow = completion ? completion.examples.workflows.find(candidate => candidate.workflowId === chosen) ?? null : null;
  const scenarioWorkflow: ScenarioWorkflow | null = completion
    ? null
    : journey?.workflow ?? (scenario?.preview.workflows.workflows ?? []).find(candidate => candidate.workflowId === chosen) ?? null;
  const shownPreview = journey ? journeys?.preview : scenario?.preview;
  const shippable = delivery(shownPreview, scenarioWorkflow);
  const proposal = journey ? null : linksProposal(label, scenario?.preview);
  const unread = completion ? completionUnread(label, completion) : [...unreadRows(label, scenario?.preview), ...unreadRows(label, journeys?.preview)];

  function builtPreview(workflow: ScenarioWorkflow): BuiltPreview {
    const deliverable = shippable?.checks?.deliverable === true;
    return {
      expanded: previewed,
      toggle: () => setPreviewed(!previewed),
      download: {
        disabled: !previewed || !deliverable || busy,
        run: () => {
          if (!shippable) {
            return;
          }
          if (journey && journeys) {
            void download(() => api.trafficWorkflowFile(journeys.sources, workflow.workflowId, shippable.digest));
          } else if (scenario) {
            void download(() => api.scenarioWorkflowFile(scenario.sources, workflow.workflowId, shippable.digest));
          }
        }
      },
      shown: previewed
        ? {
            title: label('ui.workflows.file', workflow.file),
            checks: checkRows(label, shippable?.checks),
            document: workflow.document,
            links: proposal
              ? {
                  ...proposal,
                  title: label('ui.workflows.links.title', proposal.file),
                  download: {
                    disabled: busy,
                    run: () => {
                      if (scenario) {
                        void download(() => api.contractLinksFile(scenario.sources, proposal.digest));
                      }
                    }
                  }
                }
              : null
          }
        : null
    };
  }

  let detail: WorkflowDetail | null = null;
  if (arazzoWorkflow && completion) {
    const opened = completion.proposal;
    detail = {
      title: arazzoWorkflow.workflowId,
      validated: false,
      needsReview: false,
      steps: completionSteps(label, arazzoWorkflow),
      variants: [],
      outcome: { kind: 'completion', review: opened ? { run: () => notify.current.onOpened(opened) } : null }
    };
  } else if (scenarioWorkflow) {
    detail = {
      title: scenarioWorkflow.name || scenarioWorkflow.workflowId,
      validated: validated(shownPreview, scenarioWorkflow),
      needsReview: journey?.journey.review === true,
      steps: stepRows(label, scenarioWorkflow),
      variants: variantRows(label, journey?.journey),
      outcome: scenarioWorkflow.built ? { kind: 'built', preview: builtPreview(scenarioWorkflow) } : { kind: 'not-built' }
    };
  }

  const way = (key: Panel, id: string, text: string): Way => ({
    key, id, recommended: key === 'traffic', text: label(text), expanded: panel === key, disabled: busy, toggle: () => toggle(key)
  });

  return {
    label,
    ways: [
      way('gherkin', 'build-from-gherkin', 'ui.workflows.fromGherkin'),
      way('arazzo', 'complete-arazzo', 'ui.workflows.fromArazzo'),
      way('traffic', 'build-from-traffic', 'ui.workflows.fromTraffic')
    ],
    gherkin: panel === 'gherkin'
      ? {
          contract: { disabled: busy, choose: setGherkinContract },
          features: { disabled: busy, choose: setFeatures },
          build: { disabled: !gherkinContract || busy, run: build }
        }
      : null,
    arazzo: panel === 'arazzo'
      ? {
          contract: { disabled: busy, choose: setArazzoContract },
          document: { disabled: busy, choose: setArazzoDocument },
          complete: { disabled: !arazzoContract || !arazzoDocument || busy, run: complete }
        }
      : null,
    traffic: panel === 'traffic'
      ? { contract: { disabled: busy, choose: setTrafficContract }, build: { disabled: !trafficContract || busy, run: buildFromTraffic } }
      : null,
    documents: documents.map(row => ({ ...row, choose: () => choose(row.key ?? row.workflowId) })),
    unread,
    detail,
    correlation: {
      placeholder: CORRELATION_HEADER,
      header: { value: header, disabled: busy, set: setHeader },
      traceFallback: { checked: traceFallback, disabled: busy, set: setTraceFallback }
    }
  };
};
