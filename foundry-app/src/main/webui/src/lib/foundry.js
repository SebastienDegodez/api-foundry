import { authorization } from './session.js';
import { textOf } from './labels.js';

// The HTTP resources of Foundry, asked in the person's language, with the
// person's session when a host page gives one (bearer token, PRD H12). A
// refusal is thrown with the message Foundry wrote for it, its reason and the
// parameters of the reason, to write the message again in another language.
export function foundry(base, language, token = async () => null) {
  async function ask(path, options = {}) {
    const headers = { Accept: 'application/json', 'Accept-Language': language(), ...authorization(await token()),
      ...(options.headers ?? {}) };
    const response = await fetch(`${base}${path}`, { ...options, headers });
    const body = await response.json().catch(() => ({}));
    if (!response.ok) {
      throw Object.assign(new Error(body.message || response.statusText), { reason: body.reason, parameters: body.parameters ?? [] });
    }
    return body;
  }

  function send(path, method, body) {
    return ask(path, { method, headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  }

  return {
    ask,
    url: path => `${base}${path}`,
    post: (path, body) => send(path, 'POST', body),
    put: (path, body) => send(path, 'PUT', body),
    form: (path, form) => ask(path, { method: 'POST', body: form })
  };
}

export function proposalPath(proposalId, suffix = '') {
  return `/api/proposals/${encodeURIComponent(proposalId)}${suffix ? `/${suffix}` : ''}`;
}

// A refusal as the person reads it in the language they have now, written from
// its reason and parameters; the message Foundry wrote for a reason the page
// does not know.
export function refusalText(label, labels, refusal) {
  return textOf(label, labels, `ui.refusal.${refusal.reason}`, refusal.message, ...(refusal.parameters ?? []));
}
