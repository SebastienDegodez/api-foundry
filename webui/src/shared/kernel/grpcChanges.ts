// How the portal writes one change of a gRPC service, the same on the « Changements » page, in the migration guides and in the
// catalogue (Foundry.Application's GrpcChangeWords writes the same in Markdown): the field, the value or the message, then what changes of
// it, « champ amount : le numéro change (2 → 5) »; then what the change does to the exchanges and to the code of a client.
import type { ApiChange, ChangeEffects } from './foundry';
import { labelOf, type Labels } from './labels';

const SEPARATOR = ' · ';

// What the client of a service does with the message: it sends it, receives it, or both.
const PARTS = new Set(['sent', 'received', 'both']);

// A type has no place in itself, a field one, a value two: it is under an equal sign.
const SUBJECTS = ['type', 'field', 'value'];

// Whether this change is one of a gRPC service; a method removed or added is written as the operation of a REST API.
export const isOfAService = (change: ApiChange) => change.kind === 'obsolete' || PARTS.has(change.part);

// Whether this key is that of a method, a message or an enumeration of a gRPC service: « METHOD CreateRefund », « MESSAGE Money ».
export const isOfGrpc = (key: string) => /^(METHOD|MESSAGE|ENUM) /.test(key);

const worded = (labels: Labels, key: string, ...parameters: unknown[]) => labelOf(labels, `ui.changes.grpc.${key}`, ...parameters);

// By its side or its verdict when there are words for it (a field added that the client must send), else by what is changed.
export function serviceChangeText(labels: Labels, { kind, sign, part, verdict, location, value }: ApiChange): string {
  const key = `${kind}.${sign}`;
  const words = [part, verdict, SUBJECTS[location.length]].map(by => `${key}.${by}`).find(candidate => `ui.changes.grpc.${candidate}` in labels) ?? key;
  return worded(labels, words, location[location.length - 1] ?? '', value);
}

// « les échanges cassent · le code du client ne change pas »: two answers that differ.
export const effectsText = (labels: Labels, { exchanges, code }: ChangeEffects) =>
  [worded(labels, `exchanges.${exchanges}`), worded(labels, `code.${code}`)].join(SEPARATOR);
