// The mock of each partner company an API is open to (FR-604), as pure functions: how it stands, in the words of the tab.
// Foundry derives the state from what was decided and from what Microcks serves; the page only writes what it answers.
import type { PartnerMock, PartnerMocks } from '../../shared/kernel/foundry';
import { labelOf, type Label, type Labels } from '../../shared/kernel/labels';
import { dayAndTime } from '../../shared/kernel/written';
import type { PartnerOpeningsGateway } from './PartnersGateway';

export type PartnerMockLine = {
  key: string;
  // « mock Lumen Bank importé · v2.3.0 · 2026-12-09 · 14 opérations · 12 exemples vérifiés ».
  text: string;
  imported: boolean;
};

export function readPartnerMocks(gateway: PartnerOpeningsGateway, name: string): Promise<PartnerMocks> {
  return gateway.partnerMocks(name);
}

// One line per mock, in the order Foundry gives the companies.
export function mockLines(labels: Labels, read: PartnerMocks): PartnerMockLine[] {
  const label: Label = (key, ...parameters) => labelOf(labels, key, ...parameters);
  return read.mocks.map(mock => ({ key: mock.mock, text: textOf(label, mock), imported: mock.standing === 'imported' }));
}

// Whether Foundry or the CI is still at work on one of them: the tab then reads them again by itself.
export function isMoving(read: PartnerMocks): boolean {
  return !read.microcksRead || read.mocks.some(mock => mock.standing !== 'imported' && mock.standing !== 'awaitingRepository');
}

function textOf(label: Label, { companyName, standing, at, served }: PartnerMock): string {
  // « 2026-12-09 », « 14:00 », in the time zone of the person.
  const [day, time] = (at && dayAndTime(at)) || [at ?? '', ''];
  return served
    ? label('ui.partners.mock.imported', companyName, served.version, day, counted(label, 'operations', served.operations), counted(label, 'examples', served.examples))
    : label(`ui.partners.mock.${standing}`, companyName, `${day} ${time}`.trim());
}

const counted = (label: Label, what: string, count: number) => label(`ui.partners.mock.${what}.${count === 1 ? 'one' : 'many'}`, count);
