// The words of the changes of a gRPC service, with the French labels of Foundry's message file.
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import { messageFile } from '../../testing/messageFile';
import { changeText } from './changes';
import { elementText } from './graphQlChanges';
import { effectsText, isOfGrpc } from './grpcChanges';
import type { ApiChange } from './foundry';

// The page receives the ui.* labels alone.
const labels = Object.fromEntries(Object.entries(messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties')))
  .filter(([key]) => key.startsWith('ui.')));

const change = (part: string, location: string[], kind: string, sign: string, verdict = 'breaking', value = ''): ApiChange => ({ part, location, kind, value, sign, verdict });

describe('the words of a change of a gRPC service', () => {
  it.each([
    [change('', [], 'operation', 'removed'), 'opération retirée'],
    [change('', [], 'obsolete', 'added', 'compatible'), 'abandon annoncé (deprecated)'],
    [change('sent', ['note'], 'obsolete', 'removed', 'compatible'), 'champ note : abandon qui n\'est plus annoncé'],
    [change('received', ['=', 'LOST'], 'obsolete', 'added', 'compatible'), 'valeur LOST : abandon annoncé (deprecated)'],
    [change('sent', ['amount'], 'renumbered', 'added', 'breaking', '2 → 5'), 'champ amount : le numéro change (2 → 5)'],
    [change('received', ['=', 'LOST'], 'renumbered', 'added', 'breaking', '3 → 4'), 'valeur LOST : le numéro change (3 → 4)'],
    [change('sent', ['reason'], 'renamed', 'added', 'risky', 'cause'), 'champ reason renommé cause, même numéro'],
    [change('sent', [], 'renamed', 'added', 'risky', 'Refund'), 'renommé Refund'],
    [change('sent', ['note'], 'field', 'added', 'compatible'), 'champ note ajouté'],
    [change('sent', ['note'], 'field', 'added'), 'champ note ajouté, obligatoire'],
    [change('both', ['note'], 'field', 'added'), 'champ note ajouté, obligatoire'],
    [change('received', [], 'stream', 'added'), 'la réponse devient un flux'],
    [change('sent', [], 'stream', 'removed'), 'la requête n\'est plus un flux'],
    [change('sent', ['note'], 'unreserved', 'added', 'risky', '5'), 'numéro 5 retiré sans être réservé : il peut resservir avec un autre sens'],
    [change('sent', [], 'unreserved', 'added', 'risky', '5 to 8'), 'numéro 5 to 8 : il n\'est plus réservé et peut resservir avec un autre sens']
  ])('writes %o', (written, expected) => {
    expect(changeText(labels, written)).toBe(expected);
  });

  it.each([
    [{ exchanges: 'broken', code: 'kept' }, 'les échanges cassent · le code du client ne change pas'],
    [{ exchanges: 'binary', code: 'changed' }, 'les échanges binaires continuent · le code du client doit changer'],
    [{ exchanges: 'uncertain', code: 'changed' }, 'une valeur peut être mal lue · le code du client doit changer'],
    [{ exchanges: 'kept', code: 'kept' }, 'les échanges continuent · le code du client ne change pas']
  ])('answers apart for the exchanges and for the code, %o', (effects, expected) => {
    expect(effectsText(labels, effects)).toBe(expected);
  });

  it.each([
    [{ kind: 'method', name: 'CreateRefund', calls: [], otherCalls: 0 }, 'méthode'],
    [{ kind: 'message', name: 'Money', calls: ['CreateRefund'], otherCalls: 0 }, 'message · utilisé par CreateRefund'],
    [{ kind: 'enum', name: 'Status', calls: ['CreateRefund', 'WatchRefunds'], otherCalls: 1 }, 'énumération · utilisé par CreateRefund, WatchRefunds, et 1 autre opération']
  ])('names what of the service changes, %o', (element, expected) => {
    expect(elementText(labels, element, 'grpc')).toBe(expected);
  });

  it('knows a method, a message or an enumeration by its key', () => {
    expect(['METHOD CreateRefund', 'MESSAGE Money', 'ENUM Status', 'GET /METHOD ', 'TYPE Money'].map(isOfGrpc)).toEqual([true, true, true, false, false]);
  });
});
