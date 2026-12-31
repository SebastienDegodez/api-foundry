// The findings another part of Foundry lists about a contract (the divergences of its traffic, what it lacks for an agent), beside those of its audit:
// the screen reads them together, under a type of their own. They come already written, and the audit judges none of them.
import type { AuditSummary, TypeTally } from '../../shared/kernel/foundry';

export type OtherFinding = {
  key: string;
  apiName: string;
  apiVersion: string;
  level: 'error' | 'warning' | 'info';
  message: string;
  where: string;
  why: string;
  // Each place, when it has several to tell.
  places?: string[];
  notes: string[];
  rule: string;
  // Where the person reads more about it; without it, « Examine » opens the screen that decides about it.
  more?: { text: string; open: () => void } | null;
  // Decided by the team not to be followed: read apart, and counted nowhere.
  settled: boolean;
};

export type OtherFindings = { type: string; findings: OtherFinding[] };

// How many findings of each level; only the other findings know « info ».
export type Tally = Pick<TypeTally, 'errors' | 'warnings'> & { infos?: number };
export type TallyOfType = Tally & { type: string };

// A contract with everything that is found about it. One that was never audited is here for its other findings alone.
export type FoundContract = Tally & {
  key: string;
  apiName: string;
  apiVersion: string;
  types: TallyOfType[];
  audited: AuditSummary | null;
  others: OtherFindings[];
};

type Api = Pick<AuditSummary, 'apiName' | 'apiVersion'>;

const nameOf = (api: Api) => `${api.apiName} ${api.apiVersion}`;

// The contracts audited, then the APIs known only by their other findings. An API audited in Microcks and in git gets them
// once, on its primary source.
export function foundContracts(audited: AuditSummary[], others: OtherFindings[]): FoundContract[] {
  const holders = holdersOf(audited);
  const known = audited.map(contract => foundOf(contract.key, contract, contract, holders.get(nameOf(contract)) === contract.key ? others : []));
  const unknown = new Map(others.flatMap(other => other.findings).filter(finding => !holders.has(nameOf(finding))).map(finding => [nameOf(finding), finding]));
  return [...known, ...[...unknown].map(([name, api]) => foundOf(`unaudited:${name}`, api, null, others))];
}

// The contract that holds the other findings of each API: its primary source, or the only one it has.
function holdersOf(audited: AuditSummary[]): Map<string, string> {
  const primaryLast = [...audited].sort((one, other) => Number(one.role === 'primary') - Number(other.role === 'primary'));
  return new Map(primaryLast.map(contract => [nameOf(contract), contract.key]));
}

function foundOf(key: string, api: Api, audited: AuditSummary | null, others: OtherFindings[]): FoundContract {
  const own = others
    .map(other => ({ ...other, findings: other.findings.filter(finding => nameOf(finding) === nameOf(api)) }))
    .filter(other => other.findings.length > 0);
  const types = typesWith(audited?.types ?? [], own);
  return {
    key, apiName: api.apiName, apiVersion: api.apiVersion, audited, others: own, types, ...totalOf(types)
  };
}

// The findings of every type together.
export function totalOf(types: Tally[]): Required<Tally> {
  return { errors: sum(types, 'errors'), warnings: sum(types, 'warnings'), infos: sum(types, 'infos') };
}

// The types of the audit, then those of the other findings still to follow.
export function typesWith(types: TypeTally[], others: OtherFindings[]): TallyOfType[] {
  return [...types, ...others.map(tallyOfOthers).filter(tally => tally.errors + tally.warnings + tally.infos > 0)];
}

function tallyOfOthers({ type, findings }: OtherFindings) {
  const count = (level: OtherFinding['level']) => findings.filter(finding => !finding.settled && finding.level === level).length;
  return { type, errors: count('error'), warnings: count('warning'), infos: count('info') };
}

const sum = (types: Tally[], level: keyof Tally) => types.reduce((total, tally) => total + (tally[level] ?? 0), 0);
