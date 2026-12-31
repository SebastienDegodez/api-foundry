// The ViewModel of the page of an API and of its operations (FR-103, FR-105, NFR-03), standalone only: the card of the
// API (its owner, its version), the address of its mock to copy, the date of the last pass (« ancienne » once stale), its
// operations by group, and, once one is chosen, the fields of its request with their type and the rules of the contract,
// and its examples reviewed and delivered, then apart those the team's rule accepted (EP-001-S07); the traffic counted of the
// API and of the operation, each field in how many calls of recette it appears (EP-001-S11); its context for an agent, the
// same page Foundry writes in Markdown, copied with one click (EP-002-S01, FR-206).
// Read only: the page reads what the last pass of the projection kept, never Microcks. An operation the version in force
// does not hold, as any of an API only proposed, is said on the page, with the way back to the page of the API; any other refusal is shown by the
// shell. An answer is dropped when it is no longer the one asked for (another API or operation, a new gateway, or the end
// of the screen).
import { useCallback, useEffect, useEffectEvent, useRef, useState } from 'react';
import { accessText } from '../../../shared/kernel/accesses';
import { answersView, type AnswersView } from '../../../shared/kernel/answers';
import type { ApiPage, OperationPage, OperationTrial } from '../../../shared/kernel/foundry';
import { labelOf, refusalOf, refusalText, techniqueLabel, type Label, type Labels, type Refusal } from '../../../shared/kernel/labels';
import type { OperationsGateway } from '../../application/OperationsGateway';
import { openedPage } from '../../application/openedPage';
import { cardFacts, cardLine, consumerLines, exampleLines, examplesByOperation, fieldRows, operationDivergencesText, operationGroups, operationTrafficText, qualityFacts, unownedText, type CardFact, type ConsumerLines, type ExampleLine, type ExampleLines, type FieldRow, type OperationExamplesGroup, type OperationGroup, type QualityFacts, type VerbAndPath, verbAndPath } from '../../application/operations';
import { ownerText, protocolText } from '../../../shared/kernel/apiFacts';
import { versionText } from '../../../shared/kernel/written';

export type OperationPageViewModelInput = {
  api: OperationsGateway;
  // The name of the API whose page is open.
  name: string;
  // The operation the page opens on, as its page names it (one the search found, EP-001-S05); none for the page of the API.
  operation?: string | null;
  labels: Labels;
  onRefusal: (refusal: Refusal | null) => void;
  // Back to the catalogue.
  onBack: () => void;
  // Writes the address of the mock, or the context of the operation, where the person pastes it; the browser's clipboard by default.
  copyText?: (text: string) => Promise<void>;
  // The tab the page opens on (EP-001-S24): « Opérations » by default, « Changements » from the name of a card.
  tab?: ApiTab;
  // Whether the page has the tab « Changements », whose content app/ builds from the changes of the API.
  changes?: boolean;
  // Whether the page has the tab « SDK », whose content app/ builds (EP-004-S02).
  sdk?: boolean;
  // Whether the page has the tab « Partenaires », whose content app/ builds (FR-601): who the API is open to outside.
  partners?: boolean;
  // Whether the page has the tab « Guides », whose content app/ builds: the API has guides of its team.
  guides?: boolean;
  // Whether the page has the tab « Agent », whose content app/ builds: an agent serves the API, or its team has a card to correct.
  agent?: boolean;
};

// The tabs of the page of an API, in the order of the mock-up (docs/portal/maquettes/portal-sdk.png); « SDK » since the
// typed .NET client is delivered (EP-004-S02), shown when app/ gives its content; « Partenaires » last (FR-601), the
// mock-up drawing no such tab, shown when app/ gives its content; « Guides » second, what to read before the detail, then « Agent », who else may do the work.
export type ApiTab = 'operations' | 'guides' | 'agent' | 'examples' | 'sdk' | 'changes' | 'quality' | 'partners';
export type TabView = { key: ApiTab; label: string };

// The operation chosen: its fields, and its examples reviewed and delivered, then apart those of the team's rule (EP-001-S07);
// its traffic counted, dated, and whether the column « Vu dans le trafic » is shown, once it was observed (EP-001-S11).
export type OperationView = {
  name: string;
  key: string;
  group: string | null;
  // What the contract says of the operation, as written and never interpreted; none when it says nothing (EP-001-S18).
  description: string | null;
  // The authentication it asks for, in words; none when Foundry never knows it.
  access: string | null;
  // The mock answers without the access the operation asks for: the page says so beside its address.
  mockSkipsAccess: boolean;
  rows: FieldRow[];
  // What the contract says of its fields waits for the next pass.
  awaitsMeanings: boolean;
  // Its responses with their fields; none while Foundry knows none of them.
  answers: AnswersView | null;
  // Its contract / traffic divergences, dated, on the card of its fields (EP-001-S23); never a verdict.
  divergences: string;
  examples: ExampleLines;
  traffic: string | null;
  trafficStale: boolean;
  seenColumn: boolean;
  // The services seen calling it in the traffic counted, dated (EP-003-S01); none before Foundry counted it.
  consumers: ConsumerLines | null;
} & VerbAndPath;

// The tabs of the reviewed examples of the operation chosen (EP-001-S22): the first four, then « +2 » for the others until
// asked, and the example shown, the first until another is chosen.
export type ExampleTabsView = { tabs: ExampleLine[]; more: number; shown: ExampleLine | null };

export type OperationPageViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  name: string;
  // The header of the page (EP-001-S24): its protocol, its owner and its version, once the page is read.
  header: { protocol: string; protocolKey: string; owner: string; version: string } | null;
  // When it was imported, in place of its tabs whatever tab was asked, when no team owns it (A4.2); none otherwise.
  unowned: string | null;
  tabs: TabView[];
  tab: ApiTab;
  chooseTab: (tab: ApiTab) => void;
  // The examples of each operation (tab « Exemples ») and the quality of the API (tab « Qualité »), once the page is read.
  examples: OperationExamplesGroup[];
  quality: QualityFacts | null;
  // Once the page is read.
  card: string | null;
  // The facts of the card of the API (EP-001-S23): owner, contract, traffic, audit and last pass.
  cardFacts: CardFact[];
  mockUrl: string | null;
  // Whether it is an Events API: each operation shows its channel, and no address answers a call.
  events: boolean;
  // Whether it is a GraphQL API: each operation shows what its schema says, and the page of the API lists them with their description.
  graphQl: boolean;
  // Whether it is a gRPC service: each method shows what its contract says, and the page of the API lists them.
  grpc: boolean;
  // Where its contract in force is downloaded; none when there is none to give.
  contract: string | null;
  copied: boolean;
  // Once the context of the operation chosen is in the clipboard (EP-002-S01).
  contextCopied: boolean;
  // The trial of the operation chosen on the mock of its API, none when Foundry knows no Microcks (EP-001-S08), and whether
  // its panel is open.
  trial: OperationTrial | null;
  // What the contract says of the request the trial sends: its verb and path, and its fields.
  contractOfTrial: Pick<OperationPage, 'key' | 'fields'> | null;
  trialOpen: boolean;
  groups: OperationGroup[];
  // The operation chosen, once Foundry answered it.
  chosen: string | null;
  operation: OperationView | null;
  // « Opération introuvable dans la version en vigueur », when the version in force no longer holds the one chosen.
  notFound: string | null;
  choose: (operation: string) => void;
  backToApi: () => void;
  copy: () => void;
  // Copies the context of the operation chosen for an agent, as Foundry writes it in Markdown (FR-206).
  copyContext: () => void;
  // The tabs of the reviewed examples of the operation chosen, the example shown, and the way to show another or all (EP-001-S22).
  exampleTabs: ExampleTabsView | null;
  // « Ouvrir dans Microcks »: the example shown there, else the operation; none without Microcks.
  microcksUrl: string | null;
  showExample: (example: string) => void;
  showAllExamples: () => void;
  // Opens and closes the panel « Essayer » of the operation chosen (EP-001-S08).
  openTrial: () => void;
  closeTrial: () => void;
  back: () => void;
};

const clipboard = (text: string) => navigator.clipboard.writeText(text);

type Technique = (code: string) => string;

const TABS: ApiTab[] = ['operations', 'guides', 'agent', 'examples', 'sdk', 'changes', 'quality', 'partners'];

// How many example tabs the card shows before « +2 », as the mock-up draws it.
const EXAMPLE_TABS = 4;

function exampleTabs(reviewed: ExampleLine[], shownKey: string | null, all: boolean): ExampleTabsView | null {
  if (reviewed.length === 0) {
    return null;
  }
  const tabs = all ? reviewed : reviewed.slice(0, EXAMPLE_TABS);
  return { tabs, more: reviewed.length - tabs.length, shown: tabs.find(line => line.key === shownKey) ?? tabs[0] ?? null };
}

// Where Microcks shows what the page shows: the example of the tab chosen, else the operation.
function microcksAddress(operation: ApiPage['operation'], tabs: ExampleTabsView | null): string | null {
  const example = operation?.examples?.reviewed.find(reviewed => reviewed.example === tabs?.shown?.key);
  return example?.microcksUrl ?? operation?.microcksUrl ?? null;
}

// The tabs app/ gives a content for, beside those every page has.
type OfferedTabs = Required<Pick<OperationPageViewModelInput, 'changes' | 'sdk' | 'partners' | 'guides' | 'agent'>>;

function tabViews(label: Label, offered: OfferedTabs): TabView[] {
  const missing = new Set<ApiTab>((['changes', 'sdk', 'partners', 'guides', 'agent'] as const).filter(key => !offered[key]));
  return TABS.filter(key => !missing.has(key)).map(key => ({ key, label: label(`ui.api.tab.${key}`) }));
}

type PageFacts = Pick<OperationPageViewModel, 'header' | 'unowned' | 'examples' | 'quality' | 'card' | 'cardFacts' | 'mockUrl' | 'groups'>;

const GRPC = 'GRPC';

// What the page says before Foundry answered.
const UNREAD: PageFacts = { header: null, unowned: null, examples: [], quality: null, card: null, cardFacts: [], mockUrl: null, groups: [] };

function headerOf(label: Label, page: ApiPage): OperationPageViewModel['header'] {
  const protocol = page.protocol ?? '';
  return {
    protocol: protocol && protocolText(label, protocol),
    protocolKey: protocol.toLowerCase(),
    owner: ownerText(label, page.owner),
    version: versionText(page.version)
  };
}

// What the page says of the API, whatever the operation chosen.
function pageFacts(label: Label, technique: Technique, page: ApiPage): PageFacts {
  return {
    header: headerOf(label, page),
    unowned: unownedText(label, page),
    examples: examplesByOperation(label, technique, page.examples),
    quality: qualityFacts(label, page),
    card: cardLine(label, page),
    cardFacts: cardFacts(label, page),
    mockUrl: page.mockUrl ?? null,
    groups: operationGroups(label, page.operations, page.protocol === GRPC ? 'ui.grpc.methods' : undefined)
  };
}

// What the page says of the operation chosen.
function operationView(label: Label, technique: Technique, page: ApiPage, operation: NonNullable<ApiPage['operation']>): OperationView {
  return {
    name: operation.operation, key: operation.key, ...verbAndPath(operation.key), group: operation.group, description: operation.description || null,
    rows: fieldRows(label, operation.fields, operation.traffic, operation.added),
    awaitsMeanings: operation.awaitsMeanings ?? false,
    access: accessText(label, operation), mockSkipsAccess: !!operation.security?.length,
    answers: answersView(label, operation),
    divergences: operationDivergencesText(label, page, operation),
    examples: exampleLines(label, technique, operation.examples),
    traffic: operationTrafficText(label, operation.traffic),
    trafficStale: operation.traffic?.stale ?? false,
    seenColumn: operation.traffic?.observed ?? false,
    consumers: consumerLines(label, operation.traffic)
  };
}

export function useOperationPageViewModel({
  api, name, operation: opening = null, labels, onRefusal, onBack, copyText = clipboard, tab: openingTab = 'operations', changes = false, sdk = false, partners = false, guides = false, agent = false
}: OperationPageViewModelInput): OperationPageViewModel {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const reportRefusal = useEffectEvent((refusal: Refusal | null) => onRefusal(refusal));
  const [page, setPage] = useState<ApiPage | null>(null);
  const [chosen, setChosen] = useState<string | null>(opening);
  const [notFound, setNotFound] = useState<Refusal | null>(null);
  const [copied, setCopied] = useState(false);
  const [contextCopied, setContextCopied] = useState(false);
  const [trialOpen, setTrialOpen] = useState(false);
  const [tab, setTab] = useState<ApiTab>(openingTab);
  const [shownExample, setShownExample] = useState<string | null>(null);
  const [allExamples, setAllExamples] = useState(false);
  // The reading of one page through one gateway: another API or operation, a new gateway, or the end of the screen, closes
  // it. The operation chosen belongs to the API: app/ opens the page of another API as a new screen.
  const reading = useRef(0);

  useEffect(() => {
    const thisReading = ++reading.current;
    setNotFound(null);
    setCopied(false);
    setContextCopied(false);
    setTrialOpen(false);
    setShownExample(null);
    setAllExamples(false);
    openedPage(api, name, chosen).then(opened => {
      if (thisReading === reading.current) {
        setPage(shown => opened.page ?? shown);
        setNotFound(opened.notFound);
      }
    }, error => {
      if (thisReading === reading.current) {
        reportRefusal(refusalOf(error));
      }
    });
    return () => {
      reading.current++;
    };
  }, [api, name, chosen]);

  const shown = page?.name === name ? page : null;
  const operation = shown?.operation && shown.operation.operation === chosen && !notFound ? shown.operation : null;
  const technique: Technique = code => techniqueLabel(labels, code);
  const view = shown && operation && operationView(label, technique, shown, operation);
  const tabs = tabViews(label, { changes, sdk, partners, guides, agent });
  const reviewed = view && exampleTabs(view.examples.reviewed, shownExample, allExamples);
  return {
    ...(shown ? pageFacts(label, technique, shown) : UNREAD),
    label,
    name,
    tabs,
    events: shown?.protocol === 'EVENT',
    graphQl: shown?.protocol === 'GRAPHQL',
    grpc: shown?.protocol === GRPC,
    // The tab chosen may not be there yet, or no longer: its content is read apart from the page.
    tab: tabs.some(offered => offered.key === tab) ? tab : 'operations',
    chooseTab: setTab,
    copied,
    contextCopied,
    trial: operation?.trial ?? null,
    contractOfTrial: operation,
    trialOpen: trialOpen && Boolean(operation?.trial),
    contract: shown?.downloadable ? api.contractUrl(name) : null,
    chosen,
    operation: view,
    notFound: notFound && refusalText(labels, notFound),
    choose: chosenOperation => {
      setChosen(chosenOperation);
      setTab('operations');
    },
    backToApi: () => setChosen(null),
    copy: () => {
      const thisReading = reading.current;
      if (shown?.mockUrl) {
        copyText(shown.mockUrl).then(() => thisReading === reading.current && setCopied(true), error => onRefusal(refusalOf(error)));
      }
    },
    copyContext: () => {
      const thisReading = reading.current;
      if (operation) {
        api.operationContext(name, operation.operation)
          .then(copyText)
          .then(() => thisReading === reading.current && setContextCopied(true), error => onRefusal(refusalOf(error)));
      }
    },
    exampleTabs: reviewed,
    microcksUrl: microcksAddress(operation, reviewed),
    showExample: setShownExample,
    showAllExamples: () => setAllExamples(true),
    openTrial: () => setTrialOpen(true),
    closeTrial: () => setTrialOpen(false),
    back: onBack
  };
}
