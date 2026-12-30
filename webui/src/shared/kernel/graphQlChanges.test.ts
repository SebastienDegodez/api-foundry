// The words of the changes of a GraphQL API, with the French labels of Foundry's message file.
import { resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import { messageFile } from '../../testing/messageFile';
import { changeText } from './changes';
import { notComparedLines } from './eventChanges';
import { elementText, isOfGraphQl } from './graphQlChanges';
import type { ApiChange } from './foundry';

// The page receives the ui.* labels alone.
const labels = Object.fromEntries(Object.entries(messageFile(resolve(process.cwd(), '..', 'src/Foundry.Infrastructure/Resources/i18n/messages_fr.properties')))
  .filter(([key]) => key.startsWith('ui.')));

const change = (part: string, location: string[], kind: string, sign: string, verdict = 'breaking', value = ''): ApiChange => ({ part, location, kind, value, sign, verdict });

describe('the words of a change of a GraphQL API', () => {
  it.each([
    [change('', [], 'operation', 'removed'), 'opération retirée'],
    [change('', [], 'deprecated', 'added', 'compatible'), 'opération : abandon annoncé (@deprecated)'],
    [change('output', ['rating'], 'property', 'removed'), 'champ rating retiré'],
    [change('output', ['rating'], 'deprecated', 'added', 'compatible'), 'champ rating : abandon annoncé (@deprecated)'],
    [change('output', ['HORROR'], 'deprecated', 'added', 'compatible', 'HORROR'), 'valeur HORROR : abandon annoncé (@deprecated)'],
    [change('output', [], 'type', 'added', 'risky', '[Film]'), 'résultat devient de type [Film]'],
    [change('output', ['[]'], 'non-null', 'removed'), 'élément du résultat peut désormais être vide'],
    [change('output', ['similar', '[]'], 'non-null', 'added', 'compatible'), 'champ similar[] ne peut plus être vide'],
    [change('input', ['()', 'locale'], 'parameter', 'added'), 'argument locale ajouté, obligatoire'],
    [change('input', ['()', 'locale'], 'parameter', 'added', 'compatible'), 'argument locale ajouté'],
    [change('output', ['similar', '()', 'first'], 'required', 'added'), 'argument first de similar devient obligatoire'],
    [change('output', ['similar', '()', 'ids', '[]'], 'non-null', 'added'), 'argument ids[] de similar n\'accepte plus une valeur vide'],
    [change('input', ['stars'], 'default', 'added', 'compatible', '5'), 'champ stars : valeur par défaut 5 ajoutée'],
    [change('output', ['DRAMA'], 'enum-value', 'removed', 'breaking', 'DRAMA'), 'valeur DRAMA retirée de celles que le client reçoit'],
    [change('input', ['DRAMA'], 'enum-value', 'removed', 'breaking', 'DRAMA'), 'valeur DRAMA retirée de celles que le client envoie'],
    [change('output', ['[oneOf]', 'Shop'], 'member', 'added', 'risky', 'Shop'), 'Shop ajouté aux types possibles'],
    [change('output', [], 'implements', 'removed', 'breaking', 'Node'), 'n\'implémente plus Node'],
    [change('output', [], 'nature', 'added', 'risky', 'interface'), 'devient une interface'],
    [change('input', [], 'only-one', 'added'), 'demande désormais exactement un champ (@oneOf)']
  ])('writes %o', (written, expected) => {
    expect(changeText(labels, written)).toBe(expected);
  });

  it('names the result a union of which something else than a member changes', () => {
    expect(changeText(labels, change('output', ['[oneOf]', 'Shop'], 'type', 'removed', 'breaking', 'Shop'))).toBe('résultat n\'est plus de type Shop');
  });

  it.each([
    [{ kind: 'query', name: 'film', calls: [], otherCalls: 0 }, 'requête'],
    [{ kind: 'type', name: 'Film', calls: ['QUERY film'], otherCalls: 0 }, 'type · utilisé par QUERY film'],
    [{ kind: 'type', name: 'Film', calls: ['QUERY film', 'QUERY search'], otherCalls: 1 }, 'type · utilisé par QUERY film, QUERY search, et 1 autre opération'],
    [{ kind: 'type', name: 'Film', calls: ['QUERY film'], otherCalls: 1300 }, 'type · utilisé par QUERY film, et 1 300 autres opérations']
  ])('names what of the schema changes, %o', (element, expected) => {
    expect(elementText(labels, element).replace(/\s/g, ' ')).toBe(expected);
  });

  it('names a type the schema does not declare among what was not compared', () => {
    expect(notComparedLines(labels, { places: [{ channel: null, location: ['Place'], kind: 'undeclared', value: '' }], others: 0 }))
      .toEqual(['Place : le contrat ne dit pas ce qu\'est ce type']);
  });

  it('knows an operation or a type of a GraphQL API by its key', () => {
    expect(['QUERY film', 'MUTATION addReview', 'SUBSCRIPTION reviewAdded', 'TYPE Film', 'GET /films', 'SEND QUERY film'].map(isOfGraphQl))
      .toEqual([true, true, true, true, false, false]);
  });
});
