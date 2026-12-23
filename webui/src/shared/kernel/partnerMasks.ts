import type { PartnerMask } from './foundry';
import type { Label } from './labels';

// What a mask hides from the partners (FR-602), in words: « methods.delete », « internalRiskScore de payments.get (réponse
// 200) », « l'exemple 422 AMOUNT_EXCEEDS_PAYMENT de refunds.create ».
export function maskText(label: Label, mask: PartnerMask): string {
  if (mask.field) {
    return mask.field.status === null
      ? label('ui.partners.mask.request', mask.field.path, mask.name)
      : label('ui.partners.mask.response', mask.field.path, mask.name, mask.field.status);
  }
  return mask.example === null ? mask.name : label('ui.partners.mask.example', mask.example, mask.name);
}
