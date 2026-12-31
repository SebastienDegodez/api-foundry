// The ViewModel of the Quality screen (PRD §19, Audit des contrats; E1.9, E1.19), zone by zone: the header with the last
// audit, the ruleset it ran (before any audit, the one the team chose), the rules it disabled (E1.18) and « Run audit »;
// the types of findings, which filter everything below; the contracts audited in Microcks and in git with what the filter
// leaves of them; and the contract selected, its findings under their type, its SARIF report and « Fix », the corrected
// version of that contract as a minimal patch (E1.9, E1.15), previewed before its pull request. Every figure and every
// type comes from the HTTP resources.
//
// The findings another part of Foundry lists (the divergences of the traffic, what a contract lacks for an agent) are read with those of the audit: they count
// in every figure, and « Examine » opens the screen that decides about one.
//
// The list and the contract stand side by side; on a narrow screen one replaces the other, and the focus follows.
//
// Every answer is dropped when it is no longer the one the screen waits for: a contract read late is dropped when another
// was chosen since (the findings and their correction go together), and every answer ends with the screen. The audit a
// person runs is the one answer never dropped by something else: while it runs the contracts cannot be opened, and the
// correction cannot be previewed; the preview opens on the correction the screen shows, as it was read.
import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';
import type { AuditFinding, AuditOverview, ContractAudit, CorrectionPreview } from '../../shared/kernel/foundry';
import type { AuditGateway } from '../application/AuditGateway';
import {
  contractsOf, disabledText, filterKept, fixText, groupsOf, isAuditedTwice, lastAudit, latestAudit, levels, messageParts, ruleText,
  shownText, sourceFile, sourceText, tallyOf, typeChoices, typeName, typesText, where, type LevelCount, type MessagePart, type TypeFilter
} from '../application/audit';
import {
  foundContracts, typesWith, type FoundContract, type OtherFinding, type OtherFindings, type TallyOfType
} from '../application/otherFindings';
import { useFocus, type FocusNode } from '../../shared/useFocus/useFocus';
import { labelOf, refusalOf, refusalText, type Labels, type Refusal } from '../../shared/kernel/labels';

export type AuditViewModelInput = {
  api: AuditGateway;
  labels: Labels;
  // The contract another screen leads here for; the first one otherwise.
  opening?: { name: string; version: string } | null | undefined;
  // The type another screen leads here for: the filter starts on it, and shows every type when it has no finding.
  openingType?: string | null | undefined;
  // The findings the audit does not make, kept by the caller, and what it could not read of them.
  others?: OtherFindings[] | undefined;
  notices?: string[] | undefined;
  // The audits as the screen last read them: the figure of the Audit entry of the navigation.
  onAudited: (overview: AuditOverview) => void;
  onRefusal: (refusal: Refusal | null) => void;
};

export type ContractRow = {
  key: string;
  selected: boolean;
  api: string;
  // Where it was read, when its name and version alone leave a doubt.
  source: string | null;
  levels: LevelCount[];
  types: string;
  open: () => void;
};

export type FindingRow = {
  key: string;
  message: (MessagePart & { key: string })[];
  where: { text: string; code: boolean };
  level: { kind: string; text: string };
  why: string;
  // Each place, when there are several.
  places: { key: string; site: string }[];
  notes: { key: string; text: string }[];
  rule: string;
  node: FocusNode;
  // Opens the screen where the person decides about it, or reads more; null for a finding of the audit.
  action: { text: string; ariaLabel: string; open: () => void } | null;
};

export type FindingGroupView = { key: string; title: string; count: number; findings: FindingRow[] };

export type AuditedContractView = {
  key: string;
  title: string;
  origin: string;
  levels: LevelCount[];
  groups: FindingGroupView[];
  // The findings the team decided not to follow, counted nowhere.
  settled: FindingGroupView | null;
  // What is said when there is no finding.
  clean: string | null;
  // The report, which holds the findings of the audit alone; null before any audit.
  sarif: { address: string; note: string | null } | null;
  fix: { text: string; disabled: boolean; open: () => void } | null;
  uncorrectable: string | null;
};

export type AuditViewModel = {
  label: (key: string, ...parameters: unknown[]) => string;
  // The audits are read once; a failed first reading shows the screen without them.
  status: 'loading' | 'ready' | 'failed';
  lastAudit: string | null;
  ruleset: string;
  disabled: string | null;
  run: { text: string; disabled: boolean; run: () => void };
  unreached: { key: string; text: string }[];
  notices: { key: string; text: string }[];
  unreadable: string | null;
  // The contract the screen was opened for, when the audit does not have it: none is then chosen in its place.
  missing: string | null;
  types: { key: string; text: string; chosen: boolean; choose: () => void }[];
  // What the filter leaves, announced each time it changes.
  shown: string;
  contracts: ContractRow[];
  contract: AuditedContractView | null;
  // On a narrow screen, whether the contract replaces the list.
  reading: boolean;
  backToList: () => void;
  nodeOf: (...keys: string[]) => FocusNode;
  // The correction being previewed, which replaces the screen.
  correcting: CorrectionPreview | null;
  closeCorrection: () => void;
  // The key of the other finding examined, which replaces the screen too.
  examining: string | null;
  closeExamination: () => void;
};

export const TITLE = 'title';
export const FIX = 'fix';

const NO_OTHERS: OtherFindings[] = [];
const lineOf = (key: string) => `finding ${key}`;

export const useAuditViewModel = ({ api, labels, opening, openingType = null, others = NO_OTHERS, notices = [], onAudited, onRefusal }: AuditViewModelInput): AuditViewModel => {
  const label = useCallback((key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters), [labels]);
  const notify = useRef({ onAudited, onRefusal });
  useLayoutEffect(() => {
    notify.current = { onAudited, onRefusal };
  }, [onAudited, onRefusal]);
  const openingNow = useRef(opening);
  const openingTypeNow = useRef(openingType);
  const refuse = (error: unknown) => notify.current.onRefusal(refusalOf(error));

  const [status, setStatus] = useState<'loading' | 'ready' | 'failed'>('loading');
  const [overview, setOverview] = useState<AuditOverview | null>(null);
  const [selected, setSelected] = useState<string | null>(null);
  const [audit, setAudit] = useState<ContractAudit | null>(null);
  const [running, setRunning] = useState(false);
  // The ruleset the team chose, shown before any audit.
  const [chosen, setChosen] = useState<string | null>(null);
  const [correction, setCorrection] = useState<CorrectionPreview | null>(null);
  const [uncorrectable, setUncorrectable] = useState<Refusal | null>(null);
  // A contract is being read: the correction shown is the previous one's.
  const [switching, setSwitching] = useState(false);
  const [previewing, setPreviewing] = useState<CorrectionPreview | null>(null);
  const [examining, setExamining] = useState<string | null>(null);
  const [wantedType, setWantedType] = useState<TypeFilter>(openingType);
  const [reading, setReading] = useState(Boolean(opening));
  const { nodeOf, focusOn } = useFocus();

  // The screen of one API: a change of API, or the end of the screen, closes it.
  const scope = useRef(0);
  // Each contract asked for takes a number: only the latest one shows its findings and its correction.
  const showing = useRef(0);
  const busy = useRef(false);
  const selectedNow = useRef(selected);
  const typeNow = useRef(wantedType);
  const othersNow = useRef(others);
  useLayoutEffect(() => {
    selectedNow.current = selected;
    typeNow.current = wantedType;
    othersNow.current = others;
  }, [selected, wantedType, others]);

  // The findings of a contract, then its correction beside them; nothing is asked for one that was never audited. Resolves with false when something newer took the place
  // of this answer (nothing is shown), and rejects only when the answer is still the one waited for.
  const show = useCallback(async (contract: FoundContract | null, mine: number): Promise<boolean> => {
    const turn = ++showing.current;
    const current = () => mine === scope.current && turn === showing.current;
    if (!contract?.audited) {
      setSelected(contract?.key ?? null);
      setAudit(null);
      setCorrection(null);
      setUncorrectable(null);
      setSwitching(false);
      return true;
    }
    const { key } = contract;
    setSwitching(true);
    let found: ContractAudit;
    try {
      found = await api.contractAudit(key);
    } catch (error) {
      if (!current()) {
        return false;
      }
      setSwitching(false);
      throw error;
    }
    if (!current()) {
      return false;
    }
    setSelected(key);
    setAudit(found);
    setCorrection(null);
    setUncorrectable(null);
    setSwitching(false);
    api.contractCorrection(key).then(
      answer => current() && setCorrection(answer),
      (error: unknown) => current() && setUncorrectable(refusalOf(error))
    );
    return true;
  }, [api]);

  // The contracts audited: the one selected stays when the filter still shows it, else the one the screen was opened for, none
  // when the audit does not have it; else the first the filter shows.
  const listed = useCallback(async (answer: AuditOverview, mine: number): Promise<void> => {
    setOverview(answer);
    setStatus('ready');
    if (!answer.ruleset) {
      api.auditRules().then(
        rules => mine === scope.current && setChosen(rules.ruleset),
        () => mine === scope.current && setChosen(null)
      );
    }
    notify.current.onAudited(answer);
    const wanted = openingNow.current;
    const contracts = foundContracts(answer.contracts, othersNow.current);
    const listing = contractsOf(contracts, filterKept(typesWith(answer.types, othersNow.current), typeNow.current));
    const kept = listing.find(contract => contract.key === selectedNow.current)
      ?? (wanted ? contracts.find(contract => contract.audited && contract.apiName === wanted.name && contract.apiVersion === wanted.version) : listing[0]);
    try {
      await show(kept ?? null, mine);
    } catch (error) {
      // Findings that cannot be read are not shown for a contract that may be gone.
      setSelected(null);
      setAudit(null);
      setCorrection(null);
      setUncorrectable(null);
      throw error;
    }
  }, [api, show]);

  useEffect(() => {
    const mine = ++scope.current;
    showing.current++;
    busy.current = false;
    setStatus('loading');
    setOverview(null);
    setSelected(null);
    setAudit(null);
    setRunning(false);
    setChosen(null);
    setCorrection(null);
    setUncorrectable(null);
    setSwitching(false);
    setPreviewing(null);
    setExamining(null);
    setWantedType(openingTypeNow.current);
    setReading(Boolean(openingNow.current));
    api.auditOverview().then(
      answer => {
        if (mine === scope.current) {
          listed(answer, mine).catch(refuse);
        }
      },
      (error: unknown) => {
        if (mine === scope.current) {
          setStatus('failed');
          refuse(error);
        }
      }
    );
    return () => {
      if (scope.current === mine) {
        scope.current++;
      }
      showing.current++;
    };
  }, [api, listed]);

  const contracts = foundContracts(overview?.contracts ?? [], others);
  const types: TallyOfType[] = typesWith(overview?.types ?? [], others);
  const type = filterKept(types, wantedType);
  const listing = contractsOf(contracts, type);
  const ruleset = overview?.ruleset || chosen || '—';
  // The contract selected; without any, the first one listed when there is nothing to read of its audit.
  const first = !opening && status !== 'loading' && listing[0]?.audited === null ? listing[0] : undefined;
  const current = selected === null ? first : contracts.find(contract => contract.key === selected);
  const shownContract = current && (audit || !current.audited) ? current : null;

  async function run() {
    if (busy.current || status === 'loading') {
      return;
    }
    const mine = scope.current;
    busy.current = true;
    setRunning(true);
    try {
      const answer = await api.runAudit();
      if (mine !== scope.current) {
        return;
      }
      await listed(answer, mine);
      notify.current.onRefusal(null);
    } catch (error) {
      if (mine === scope.current) {
        refuse(error);
      }
    } finally {
      if (mine === scope.current) {
        busy.current = false;
        setRunning(false);
      }
    }
  }

  function open(contract: FoundContract) {
    if (busy.current) {
      return;
    }
    show(contract, scope.current).then(
      shown => {
        if (shown) {
          setReading(true);
          focusOn(TITLE);
          notify.current.onRefusal(null);
        }
      },
      refuse
    );
  }

  // The filter; the contract selected gives way to the first one shown when it has no finding of the type.
  function choose(wanted: TypeFilter) {
    setWantedType(wanted);
    const listing = contractsOf(contracts, wanted);
    if (busy.current || listing.some(contract => contract.key === current?.key)) {
      return;
    }
    show(listing[0] ?? null, scope.current).then(shown => shown && notify.current.onRefusal(null), refuse);
  }

  const nameOf = (contract: Pick<FoundContract, 'apiName' | 'apiVersion'>) => `${contract.apiName} ${contract.apiVersion}`;
  const levelOf = (kind: string) => ({ kind, text: label(`ui.audit.level.${kind}`) });

  // A finding of the audit, then one of another part of Foundry, as the same line.
  const auditRow = (finding: AuditFinding, key: string): FindingRow => ({
    key,
    message: messageParts(labels, finding).map((part, at) => ({ ...part, key: `${at}` })),
    where: where(label, finding),
    level: levelOf(finding.level),
    why: label(`ui.audit.why.${finding.rule}`),
    places: finding.places.length > 1 ? finding.places.map((place, at) => ({ key: `${at}`, site: place.site })) : [],
    notes: [],
    rule: ruleText(label, finding),
    node: nodeOf(lineOf(key)),
    action: null
  });
  const otherRow = (finding: OtherFinding): FindingRow => ({
    key: finding.key,
    message: [{ key: '0', text: finding.message, code: false }],
    where: { text: finding.where, code: true },
    level: levelOf(finding.level),
    why: finding.why,
    places: (finding.places ?? []).map(site => ({ key: site, site })),
    notes: finding.notes.map((text, at) => ({ key: `${at}`, text })),
    rule: finding.rule,
    node: nodeOf(lineOf(finding.key)),
    action: actionOf(finding)
  });
  function actionOf({ key, message, more }: OtherFinding): FindingRow['action'] {
    if (more === undefined) {
      return { text: label('ui.audit.examine'), ariaLabel: label('ui.audit.actionOf', label('ui.audit.examine'), message), open: () => !busy.current && setExamining(key) };
    }
    return more && { text: more.text, ariaLabel: label('ui.audit.actionOf', more.text, message), open: more.open };
  }

  // The findings of a contract the filter leaves, each group under the name of its type.
  function groupsShown(contract: FoundContract, found: ContractAudit | null): FindingGroupView[] {
    const lines = [
      ...(found?.findings ?? []).map((finding, index) => ({ type: finding.type, level: finding.level, row: auditRow(finding, `${index}`) })),
      ...contract.others.flatMap(other => other.findings.filter(finding => !finding.settled)
        .map(finding => ({ type: other.type, level: finding.level, row: otherRow(finding) })))
    ];
    return groupsOf(lines, types, type).map(group => ({
      key: group.type, title: typeName(label, group.type), count: group.findings.length, findings: group.findings.map(line => line.row)
    }));
  }

  function settledOf(contract: FoundContract): FindingGroupView | null {
    const rows = contract.others.filter(other => type === null || other.type === type)
      .flatMap(other => other.findings.filter(finding => finding.settled).map(otherRow));
    return rows.length === 0 ? null : { key: 'settled', title: label('ui.audit.settled'), count: rows.length, findings: rows };
  }

  function sarifOf(contract: FoundContract): AuditedContractView['sarif'] {
    return contract.audited && { address: api.sarifUrl(contract.key), note: contract.others.length > 0 ? label('ui.audit.sarif.auditOnly') : null };
  }

  function originOf({ audited }: FoundContract): string {
    if (!audited) {
      return label('ui.audit.unaudited');
    }
    const file = sourceFile(audited);
    return [sourceText(label, audited), ...(file && audited.role ? [file] : []), label('ui.audit.lastAudit', lastAudit(label, audited.auditedAt))].join(' · ');
  }

  function fixOf(): AuditedContractView['fix'] {
    const text = fixText(label, correction);
    return text === null ? null : {
      text,
      disabled: switching || running,
      open: () => {
        if (!switching && !busy.current) {
          setPreviewing(correction);
        }
      }
    };
  }

  function contractView(contract: FoundContract, found: ContractAudit | null): AuditedContractView {
    const findings = found?.findings.length ?? 0;
    return {
      key: contract.key,
      title: nameOf(found ?? contract),
      origin: originOf(contract),
      levels: levels(label, contract),
      groups: groupsShown(contract, found),
      settled: settledOf(contract),
      clean: contract.audited && findings === 0 && contract.others.length === 0 ? label('ui.audit.clean', contract.audited.ruleset) : null,
      sarif: sarifOf(contract),
      fix: fixOf(),
      uncorrectable: uncorrectable && findings > 0 ? refusalText(labels, uncorrectable) : null
    };
  }

  return {
    label,
    status,
    lastAudit: latestAudit(label, overview?.contracts ?? []),
    ruleset: label('ui.audit.ruleset', ruleset),
    disabled: disabledText(label, overview),
    run: {
      text: running ? label('ui.audit.running') : label('ui.audit.run'),
      disabled: running || status === 'loading',
      run: () => void run()
    },
    unreached: (overview?.unreached ?? []).map(source => ({ key: source, text: label(`ui.audit.unreached.${source}`) })),
    notices: notices.map(text => ({ key: text, text })),
    unreadable: overview?.unreadable.length ? label('ui.audit.unreadable', overview.unreadable.join(', ')) : null,
    missing: opening && overview && selected === null && !switching ? label('ui.audit.notAudited', opening.name, opening.version) : null,
    types: types.length === 0 ? [] : typeChoices(label, types).map(choice => ({
      key: choice.type ?? 'all', text: choice.text, chosen: choice.type === type, choose: () => choose(choice.type)
    })),
    shown: contracts.length === 0 ? '' : shownText(label, listing, type),
    contracts: listing.map(contract => ({
      key: contract.key,
      selected: contract.key === current?.key,
      api: nameOf(contract),
      source: contract.audited && isAuditedTwice(contracts, contract) ? sourceText(label, contract.audited) : null,
      levels: levels(label, tallyOf(contract, type)),
      types: typesText(label, contract, type),
      open: () => open(contract)
    })),
    contract: shownContract ? contractView(shownContract, audit) : null,
    reading: reading && shownContract !== null,
    backToList: () => {
      setReading(false);
      focusOn(...(current ? [current.key] : []));
    },
    nodeOf,
    correcting: previewing,
    closeCorrection: () => {
      setPreviewing(null);
      focusOn(FIX, TITLE);
    },
    examining,
    closeExamination: () => {
      setExamining(null);
      focusOn(...(examining === null ? [] : [lineOf(examining)]), TITLE);
    }
  };
};
