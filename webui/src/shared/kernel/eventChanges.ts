// How the portal writes one change of the contract of an Events API, the same on the « Changements » page, in the migration
// guides and in the catalogue (Foundry.Application's EventChangeWords writes the same in Markdown): the message, then what
// changes in it, « OrderCreated · champ amount retiré », « canal retiré »; and each place that was not compared, with why.
import type { ApiChange, ChannelSide, UncomparedPlace, UncomparedPlaces } from './foundry';
import { labelOf, type Labels } from './labels';
import { groupedText } from './written';

const SEPARATOR = ' · ';
const MARKERS = new Set(['[oneOf]', '[anyOf]']);

export const isOfAChannel = (change: ApiChange) => change.kind === 'channel' || change.part === 'sends' || change.part === 'receives';

const joined = (path: string, segment: string) => path === '' || segment === '[]' ? path + segment : `${path}.${segment}`;

// « champ lines[].sku », « en-tête traceId », « contenu »: what of the message, by its location.
function whatText(labels: Labels, location: string[]): string {
  const of = location[1] === 'header' ? 'header' : 'payload';
  const path = location.slice(2).filter(segment => !MARKERS.has(segment)).reduce((written, segment) => joined(written, segment), '');
  return path === '' ? labelOf(labels, `ui.changes.event.${of}`) : labelOf(labels, `ui.changes.event.${of}.field`, path);
}

export function eventChangeText(labels: Labels, change: ApiChange): string {
  const key = `ui.changes.event.${change.kind}.${change.sign}`;
  const byVerdict = `${key}.${change.verdict}`;
  const [message = ''] = change.location;
  const words = labelOf(labels, byVerdict in labels ? byVerdict : key, whatText(labels, change.location), change.value, message);
  return change.location.length > 1 ? message + SEPARATOR + words : words;
}

// « l'API envoie », « l'API reçoit ».
export const directionText = (labels: Labels, channel: ChannelSide) => labelOf(labels, `ui.changes.event.direction.${channel.direction}`);

function placeText(labels: Labels, place: UncomparedPlace): string {
  const channel = place.channel && labelOf(labels, 'ui.changes.event.side', place.channel.address, directionText(labels, place.channel));
  const where = [channel, place.location[0], place.location.length > 1 ? whatText(labels, place.location) : null].filter(Boolean);
  const why = `ui.changes.event.notCompared.${place.kind}${place.value === '' ? '' : '.named'}`;
  return labelOf(labels, 'ui.changes.event.notCompared.place', where.join(SEPARATOR), labelOf(labels, why, place.value));
}

// The places that were not compared, then how many others are not named; none when everything was compared.
export function notComparedLines(labels: Labels, uncompared: UncomparedPlaces): string[] {
  const others = uncompared.others;
  return [
    ...uncompared.places.map(place => placeText(labels, place)),
    ...others > 0 ? [labelOf(labels, `ui.changes.event.notCompared.others.${others === 1 ? 'one' : 'many'}`, groupedText(others))] : []
  ];
}
