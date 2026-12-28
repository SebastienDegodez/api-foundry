// The guides of an API as its page tells them: Foundry reads them in the repository of the team; the page only lays them out.
import type { ApiGuide, ApiGuides } from '../../shared/kernel/foundry';
import type { Label } from '../../shared/kernel/labels';
import { ownerText } from '../../shared/kernel/apiFacts';
import { dayAndTime } from '../../shared/kernel/written';
import type { GuidesGateway } from './GuidesGateway';

// The guides worth a tab; none when the API has none and its team is told nothing about them.
export async function readGuides(gateway: GuidesGateway, name: string): Promise<ApiGuides | null> {
  const guides = await gateway.apiGuides(name);
  return guides.guides.length > 0 || guides.leftOut ? guides : null;
}

// « Écrit par l'équipe payments-team. Non vérifié par Microcks ni par le trafic. »
export function originText(label: Label, guides: ApiGuides): string {
  return label('ui.guides.origin', ownerText(label, guides.owner));
}

// « Modifié le 2026-12-20 »; none when the forge told no date.
export function changedText(label: Label, guide: Pick<ApiGuide, 'changedAt'>): string | null {
  const changed = dayAndTime(guide.changedAt);
  return changed && label('ui.guides.changed', changed[0]);
}

// What the owner team is told of the guides that are not shown, a line for each limit; empty for anyone else.
export function leftOutLines(label: Label, { leftOut }: ApiGuides): string[] {
  if (!leftOut) {
    return [];
  }
  return [
    ...(leftOut.tooMany > 0 ? [label('ui.guides.leftOut.tooMany', leftOut.tooMany, leftOut.most)] : []),
    ...(leftOut.tooLong.length > 0 ? [label('ui.guides.leftOut.tooLong', leftOut.tooLong.join(', '), leftOut.longestKilobytes)] : [])
  ];
}

// The address a link of a guide may open: another site or a mail. Any other (a script, a file of the repository, a place in
// the page) leads nowhere from here, and is none.
export function openedAddress(href: string | undefined): string | null {
  return href !== undefined && /^(https?:\/\/|mailto:)/i.test(href) ? href : null;
}

// The cells a guide may lay out: far more than a person reads in one, far less than what freezes a browser.
const MOST_CELLS = 50_000;

// Whether a guide is laid out, or shown as written: each line under a header of n columns makes n cells, whatever it holds, so that a
// short text could ask for millions of them.
export function isLaidOut(text: string): boolean {
  const lines = text.split(/\r\n|\r|\n/);
  const columns = lines.filter(line => /^[\s>|:-]+$/.test(line)).map(line => line.split('|').length);
  return Math.max(0, ...columns) * lines.length <= MOST_CELLS;
}
