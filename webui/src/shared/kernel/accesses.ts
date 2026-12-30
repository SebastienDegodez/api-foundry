// The accesses that open an operation as the person reads them, shared by the page of an operation of the internal portal and
// that of the « Portail partenaires »: « Clé dans l'en-tête X-Api-Key ou Jeton porteur (en-tête Authorization) ». The Markdown of
// an agent says the same (AccessWords.cs).
import type { Label } from './labels';

const HTTP: Record<string, string> = { bearer: 'ui.operations.access.bearer', basic: 'ui.operations.access.basic' };
// Those an AsyncAPI contract adds are named beside those of OpenAPI.
const NAMED = ['oauth2', 'openIdConnect', 'mutualTLS', 'userPassword', 'X509', 'symmetricEncryption', 'asymmetricEncryption', 'plain', 'scramSha256', 'scramSha512', 'gssapi'];
const PLACES = ['header', 'query', 'cookie', 'user', 'password'];

function cut(text: string): [string, string] {
  const space = text.indexOf(' ');
  return space > 0 ? [text.slice(0, space), text.slice(space + 1)] : [text, ''];
}

function keyText(label: Label, scheme: string, [place, name]: [string, string]): string {
  return PLACES.includes(place) ? label(`ui.operations.access.key.${place}`, name) : scheme;
}

function schemeText(label: Label, scheme: string): string {
  const [kind, rest] = cut(scheme);
  if (NAMED.includes(kind)) {
    return label(`ui.operations.access.${kind}`);
  }
  switch (kind) {
    case 'http': return label(HTTP[rest.toLowerCase()] ?? 'ui.operations.access.http', rest);
    case 'apiKey': return keyText(label, scheme, cut(rest));
    case 'undefined': return label('ui.operations.access.undefined', rest);
    default: return scheme;
  }
}

export type DeclaredAccesses = { security?: string[] | null; securityOptional?: boolean; responses?: string[] | null };

// None for an operation of which Foundry never knows the accesses: that of an Events API, whose responses it does not know either.
export function accessText(label: Label, { security, securityOptional, responses }: DeclaredAccesses): string | null {
  if (!security) {
    return responses ? label('ui.operations.access.unknown') : null;
  }
  if (security.length === 0) {
    return label('ui.operations.access.none');
  }
  const choice = security.map(access => access.split(' + ').map(scheme => schemeText(label, scheme)).join(label('ui.operations.access.and')));
  return [...choice, ...(securityOptional ? [label('ui.operations.access.noneOf')] : [])].join(label('ui.operations.access.or'));
}
