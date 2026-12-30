// How the portal writes one change of a contract, the same on the « Changements » page of an API and in its migration
// guides (FR-301, FR-304): the words follow the verdict of diff.classifier v1, never reclassified.
import { eventChangeText, isOfAChannel } from './eventChanges';
import type { ApiChange } from './foundry';
import { isOfASchema, schemaChangeText } from './graphQlChanges';
import { isOfAService, serviceChangeText } from './grpcChanges';
import { labelOf, type Labels } from './labels';
import { versionText } from './written';

// The two versions of a comparison, « v2.4.1 → v3.0.0 », or « v1.0.0, même version » when the version proposed keeps its number.
export function versionsText(labels: Labels, { currentVersion, proposedVersion }: { currentVersion: string; proposedVersion: string }): string {
  return currentVersion === proposedVersion
    ? labelOf(labels, 'ui.changes.versions.same', versionText(currentVersion))
    : labelOf(labels, 'ui.changes.versions', versionText(currentVersion), versionText(proposedVersion));
}

// A property added to a request is optional when diff.classifier v1 finds it compatible, and required when it finds it
// breaking: the verdict is the algorithm's, the page only chooses its words from it.
const WORDED_BY_VERDICT = ['compatible', 'breaking'];

// One change as a person reads it: « champ reason retiré de la réponse », « champ facultatif metadata ajouté à la
// requête », « PARTIALLY_REFUNDED ajoutée à l'énumération status de la réponse »; a change of another kind is written as
// the compatibility of a correction writes it.
export function changeText(labels: Labels, change: ApiChange): string {
  if (isOfAChannel(change)) {
    return eventChangeText(labels, change);
  }
  if (isOfASchema(change)) {
    return schemaChangeText(labels, change);
  }
  if (isOfAService(change)) {
    return serviceChangeText(labels, change);
  }
  const field = change.location[change.location.length - 1] ?? '';
  const side = change.part === 'request' ? 'request' : 'response';
  const worded = `ui.changes.change.${change.kind}.${side}.${change.sign}`;
  const byVerdict = `${worded}.${change.verdict}`;
  if (change.sign === 'added' && WORDED_BY_VERDICT.includes(change.verdict) && byVerdict in labels) {
    return labelOf(labels, byVerdict, field, change.value);
  }
  if (worded in labels) {
    return labelOf(labels, worded, field, change.value);
  }
  return labelOf(labels, `ui.compatibility.change.${change.kind}.${change.sign}`, change.value, change.location.join('.'), change.part);
}
