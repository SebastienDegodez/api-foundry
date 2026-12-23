import { describe, expect, it, vi } from 'vitest';
import type { MaskableOperation, PartnerMask, PartnerOpenings } from '../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { decidePartnerMask, journalLines, maskLines, maskMove, operationChoices, partGroups, WHOLE } from './masks';

const labels = {
  'ui.partners.decision': '{0} · {1} · {2} · {3}', 'ui.partners.decision.opening': 'ouverture',
  'ui.partners.mask.request': '{0} de {1} (requête)', 'ui.partners.mask.example': 'l\'exemple {0} de {1}', 'ui.partners.mask.lift': 'Lever le masque de {0}',
  'ui.partners.mask.absent': 'absent du contrat', 'ui.partners.mask.required': 'désormais requis par {0}',
  'ui.partners.mask.decision.masking': '{0} · masque {1} · {2}', 'ui.partners.mask.decision.lifting': '{0} · lève le masque de {1} · {2}',
  'ui.partners.mask.part.request': 'Champs de la requête', 'ui.partners.mask.part.response': 'Champs de la réponse {0}', 'ui.partners.mask.part.examples': 'Exemples',
  'ui.partners.mask.part.placed': '{0} ({1})', 'ui.partners.mask.part.required': '{0}, requis', 'ui.operations.place.query': 'requête'
};
const whole: PartnerMask = { operation: 'POST /refunds', name: 'refunds.create', field: null, example: null };
const note = { place: 'body', status: null, path: 'note' };
const openings: PartnerOpenings = { api: 'acme-payments', changeable: true, companies: [], decisions: [], masks: [], maskDecisions: [], maskable: [] };
const refunds: MaskableOperation = {
  operation: 'POST /refunds', name: 'refunds.create',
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

  it('writes each mask, what the owner team must know of it, and the move that lifts it', () => {
    expect(maskLines(labels, { ...openings, masks: [
      { mask: whole, standing: 'hiding' }, { mask: { ...whole, field: note }, standing: 'required' }, { mask: { ...whole, example: 'nominal' }, standing: 'absent' }
    ] })).toEqual([
      { key: 'POST /refunds    ', text: 'refunds.create', note: null, action: 'Lever le masque de refunds.create', lift: { operation: 'POST /refunds', masked: false } },
      { key: 'POST /refunds body  note ', text: 'note de refunds.create (requête)', note: 'désormais requis par refunds.create', action: 'Lever le masque de note de refunds.create (requête)',
        lift: { operation: 'POST /refunds', field: note, masked: false } },
      { key: 'POST /refunds    nominal', text: 'l\'exemple nominal de refunds.create', note: 'absent du contrat', action: 'Lever le masque de l\'exemple nominal de refunds.create',
        lift: { operation: 'POST /refunds', example: 'nominal', masked: false } }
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
    expect(partGroups(labels, refunds)).toEqual([
      { name: 'Champs de la requête', parts: [
        { value: 'field 0', text: 'dryRun (requête)', disabled: false }, { value: 'field 1', text: 'amount, requis', disabled: true }, { value: 'field 2', text: 'note', disabled: false }
      ] },
      { name: 'Champs de la réponse 200', parts: [{ value: 'field 3', text: 'id', disabled: false }] },
      { name: 'Champs de la réponse 422', parts: [{ value: 'field 4', text: 'code', disabled: false }] },
      { name: 'Exemples', parts: [{ value: 'example 0', text: 'nominal', disabled: false }, { value: 'example 1', text: '422 AMOUNT', disabled: false }] }
    ]);
    expect(partGroups(labels, { ...refunds, fields: [], examples: [] })).toEqual([]);
  });

  it('makes the move of the part chosen', () => {
    expect(maskMove(refunds, WHOLE)).toEqual({ operation: 'POST /refunds', masked: true });
    expect(maskMove(refunds, 'field 3')).toEqual({ operation: 'POST /refunds', field: { place: 'response', status: '200', path: 'id' }, masked: true });
    expect(maskMove(refunds, 'example 1')).toEqual({ operation: 'POST /refunds', example: '422 AMOUNT', masked: true });
  });
});
