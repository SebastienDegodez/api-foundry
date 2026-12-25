import { describe, expect, it, vi } from 'vitest';
import type { MaskableOperation, MaskableParts, PartnerMask, PartnerOpenings } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { decidePartnerMask, decisionText, journalLines, maskDecision, maskLines, operationChoices, partGroups, readMaskableParts, WHOLE, guidesWithheldText, withheldText } from './masks';

const labels = {
  'ui.partners.decision': '{0} · {1} · {2} · {3}', 'ui.partners.decision.opening': 'ouverture',
  'ui.partners.mask.request': '{0} de {1} (requête)', 'ui.partners.mask.example': 'l\'exemple {0} de {1}', 'ui.partners.mask.lift': 'Lever le masque de {0}',
  'ui.partners.mask.absent': 'absent du contrat', 'ui.partners.mask.required': 'désormais requis par {0}',
  'ui.partners.mask.decision.masking': '{0} · masque {1} · {2}', 'ui.partners.mask.decision.lifting': '{0} · lève le masque de {1} · {2}',
  'ui.partners.mask.done.masking': 'Masqué : {0}', 'ui.partners.mask.done.lifting': 'Levé : {0}', 'ui.partners.masks.withheld': 'Textes retirés : {0}', 'ui.partners.guides.withheld': 'Changements lus en partie : {0}',
  'ui.partners.mask.part.request': 'Champs de la requête', 'ui.partners.mask.part.response': 'Champs de la réponse {0}', 'ui.partners.mask.part.examples': 'Exemples',
  'ui.partners.mask.part.placed': '{0} ({1})', 'ui.partners.mask.part.required': '{0}, requis', 'ui.operations.place.query': 'requête'
};
const whole: PartnerMask = { operation: 'POST /refunds', name: 'refunds.create', field: null, example: null };
const note = { place: 'body', status: null, path: 'note' };
const openings: PartnerOpenings = { api: 'acme-payments', changeable: true, missingRightIn: null, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [], withheld: 0, guidesWithheld: 0 };
const refunds: MaskableOperation = { operation: 'POST /refunds', name: 'refunds.create' };
const parts: MaskableParts = {
  operation: 'POST /refunds',
  fields: [
    { field: { place: 'query', status: null, path: 'dryRun' }, required: false }, { field: { place: 'body', status: null, path: 'amount' }, required: true },
    { field: note, required: false }, { field: { place: 'response', status: '200', path: 'id' }, required: false }, { field: { place: 'response', status: '422', path: 'code' }, required: false }
  ],
  examples: ['nominal', '422 AMOUNT']
};

describe('the masks of an API', () => {
  it('sends the decision through its gateway', async () => {
    const maskFromPartners = vi.fn(async () => openings);
    const move = { operation: 'POST /refunds', masked: true };
    expect(await decidePartnerMask(fakeFoundryApi({ maskFromPartners }), 'acme-payments', move)).toBe(openings);
    expect(maskFromPartners).toHaveBeenCalledWith('acme-payments', move);
  });

  it('reads the parts of one operation through its gateway', async () => {
    const maskableParts = vi.fn(async () => parts);
    expect(await readMaskableParts(fakeFoundryApi({ maskableParts }), 'acme-payments', 'POST /refunds')).toBe(parts);
    expect(maskableParts).toHaveBeenCalledWith('acme-payments', 'POST /refunds');
  });

  it('tells how many texts name what is masked, nothing when none does', () => {
    expect([withheldText(labels, openings), withheldText(labels, { ...openings, withheld: 3 })]).toEqual([null, 'Textes retirés : 3']);
  });

  it('tells how many published changes a company does not read whole, nothing when each is', () => {
    expect([guidesWithheldText(labels, openings), guidesWithheldText(labels, { ...openings, guidesWithheld: 2 })]).toEqual([null, 'Changements lus en partie : 2']);
  });

  it('writes each mask, what the owner team must know of it, and the move that lifts it', () => {
    expect(maskLines(labels, { ...openings, masks: [
      { mask: whole, standing: 'hiding' }, { mask: { ...whole, field: note }, standing: 'required' }, { mask: { ...whole, example: 'nominal' }, standing: 'absent' }
    ] })).toEqual([
      { key: 'POST /refunds    ', text: 'refunds.create', note: null, action: 'Lever le masque de refunds.create', lift: { mask: whole, move: { operation: 'POST /refunds', masked: false } } },
      { key: 'POST /refunds body  note ', text: 'note de refunds.create (requête)', note: 'désormais requis par refunds.create', action: 'Lever le masque de note de refunds.create (requête)',
        lift: { mask: { ...whole, field: note }, move: { operation: 'POST /refunds', field: note, masked: false } } },
      { key: 'POST /refunds    nominal', text: 'l\'exemple nominal de refunds.create', note: 'absent du contrat', action: 'Lever le masque de l\'exemple nominal de refunds.create',
        lift: { mask: { ...whole, example: 'nominal' }, move: { operation: 'POST /refunds', example: 'nominal', masked: false } } }
    ]);
  });

  it('writes the openings and the masks as one journal, the most recent first, to the minute for a mask', () => {
    const zone = process.env.TZ;
    process.env.TZ = 'UTC';
    try {
      const mask = (at: string, kind: 'masking' | 'lifting') => ({ api: 'acme-payments', by: 'Inès', at, kind, mask: whole });
      expect(journalLines(labels, {
        ...openings,
        decisions: [{ by: 'Inès', at: '2026-12-14T10:05:00Z', company: 'lumen-bank', companyName: 'Lumen Bank', kind: 'opening' }],
        maskDecisions: [mask('2026-12-15T09:00:00Z', 'lifting'), mask('2026-12-14T10:05:00Z', 'masking'), mask('2026-12-13T08:00:00Z', 'masking')]
      }).map(line => line.text)).toEqual([
        'Inès · lève le masque de refunds.create · 2026-12-15 09:00', 'Inès · 2026-12-14 · Lumen Bank · ouverture',
        'Inès · masque refunds.create · 2026-12-14 10:05', 'Inès · masque refunds.create · 2026-12-13 08:00'
      ]);
      expect(journalLines(labels, { ...openings, maskDecisions: [mask('soon', 'masking')] })).toEqual([{ key: 'soon masking POST /refunds     Inès', text: 'Inès · masque refunds.create · soon' }]);
    } finally {
      process.env.TZ = zone;
    }
  });

  it('offers each operation by its name and its key, the key alone when it has no name', () => {
    expect(operationChoices({ ...openings, maskable: [refunds, { ...refunds, name: 'POST /refunds' }] })).toEqual([
      { value: 'POST /refunds', text: 'refunds.create · POST /refunds' }, { value: 'POST /refunds', text: 'POST /refunds' }
    ]);
  });

  it('offers the fields of the request, those of each response, then the examples; a required field cannot be chosen', () => {
    expect(partGroups(labels, parts)).toEqual([
      { name: 'Champs de la requête', parts: [
        { value: 'field 0', text: 'dryRun (requête)', disabled: false }, { value: 'field 1', text: 'amount, requis', disabled: true }, { value: 'field 2', text: 'note', disabled: false }
      ] },
      { name: 'Champs de la réponse 200', parts: [{ value: 'field 3', text: 'id', disabled: false }] },
      { name: 'Champs de la réponse 422', parts: [{ value: 'field 4', text: 'code', disabled: false }] },
      { name: 'Exemples', parts: [{ value: 'example 0', text: 'nominal', disabled: false }, { value: 'example 1', text: '422 AMOUNT', disabled: false }] }
    ]);
    expect(partGroups(labels, { ...parts, fields: [], examples: [] })).toEqual([]);
  });

  it('decides of the part chosen, the whole operation until its parts are read, and says it once done', () => {
    const id = { place: 'response', status: '200', path: 'id' };
    expect(maskDecision(refunds, null, WHOLE)).toEqual({ mask: whole, move: { operation: 'POST /refunds', masked: true } });
    expect(maskDecision(refunds, parts, 'field 3')).toEqual({ mask: { ...whole, field: id }, move: { operation: 'POST /refunds', field: id, masked: true } });
    expect(maskDecision(refunds, parts, 'example 1')).toEqual({ mask: { ...whole, example: '422 AMOUNT' }, move: { operation: 'POST /refunds', example: '422 AMOUNT', masked: true } });
    const decision = maskDecision(refunds, parts, 'field 2');
    expect(decisionText(labels, decision)).toBe('Masqué : note de refunds.create (requête)');
    expect(decisionText(labels, { ...decision, move: { ...decision.move, masked: false } })).toBe('Levé : note de refunds.create (requête)');
  });
});
