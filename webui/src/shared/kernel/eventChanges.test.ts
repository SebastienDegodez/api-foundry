// The words of the changes of an Events API, with the French labels of Foundry's message file.
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import { messageFile } from '../../testing/messageFile';
import { changeText } from './changes';
import { directionText, notComparedLines } from './eventChanges';
import type { ApiChange } from './foundry';

// The page receives the ui.* labels alone.
const labels = Object.fromEntries(Object.entries(messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties')))
  .filter(([key]) => key.startsWith('ui.')));

const change = (part: string, location: string[], kind: string, sign: string, verdict = 'breaking', value = ''): ApiChange => ({ part, location, kind, value, sign, verdict });

describe('the words of a change of an Events API', () => {
  it.each([
    [change('', [], 'channel', 'removed'), 'canal retiré'],
    [change('sends', ['OrderCreated'], 'message', 'added', 'risky'), 'message OrderCreated ajouté'],
    [change('sends', ['OrderCreated', 'payload'], 'body', 'removed'), 'OrderCreated · contenu retiré'],
    [change('sends', ['OrderCreated', 'payload', 'amount'], 'property', 'removed'), 'OrderCreated · champ amount retiré'],
    [change('sends', ['OrderCreated', 'payload', 'currency'], 'property', 'added', 'compatible'), 'OrderCreated · champ currency ajouté'],
    [change('receives', ['CancelOrder', 'payload', 'reason'], 'property', 'added'), 'CancelOrder · champ reason ajouté, obligatoire'],
    [change('receives', ['CancelOrder', 'header', 'traceId'], 'required', 'added'), 'CancelOrder · en-tête traceId devient obligatoire'],
    [change('sends', ['OrderCreated', 'payload', 'lines', '[]', 'sku'], 'type', 'added', 'risky', 'integer'), 'OrderCreated · champ lines[].sku devient de type integer'],
    [change('sends', ['OrderCreated', 'payload', 'means', '[oneOf]', 'Card', 'number'], 'property', 'removed'), 'OrderCreated · champ means.Card.number retiré']
  ])('writes %o', (written, expected) => {
    expect(changeText(labels, written)).toBe(expected);
  });

  it('says the direction of a channel from the side of the API', () => {
    expect(directionText(labels, { address: 'orders/created', direction: 'sends' })).toBe('l\'API envoie');
  });

  it('names what was not compared, why, and how many other places there are', () => {
    const channel = { address: 'orders/created', direction: 'sends' };
    expect(notComparedLines(labels, {
      places: [
        { channel, location: ['OrderCreated', 'payload'], kind: 'format', value: 'Avro' },
        { channel, location: ['OrderCreated', 'header'], kind: 'elsewhere', value: '' },
        { channel, location: ['OrderCreated'], kind: 'elsewhere', value: './shared.yaml#/OrderCreated' },
        { channel: { address: 'orders/lost', direction: 'unsaid' }, location: [], kind: 'unsaid', value: '' },
        { channel: null, location: ['OrderCreated'], kind: 'elsewhere', value: '' }
      ],
      others: 2
    })).toEqual([
      'orders/created (l\'API envoie) · OrderCreated · contenu : écrit en Avro',
      'orders/created (l\'API envoie) · OrderCreated · en-têtes : une partie est écrite dans un autre fichier',
      'orders/created (l\'API envoie) · OrderCreated : renvoie à ./shared.yaml#/OrderCreated, que ce contrat ne contient pas',
      'orders/lost (sens non dit par le contrat) : le contrat ne dit pas si l\'API envoie ou reçoit',
      'OrderCreated : une partie est écrite dans un autre fichier',
      'et 2 autres parties'
    ]);
    expect(notComparedLines(labels, { places: [], others: 1 })).toEqual(['et 1 autre partie']);
  });
});
