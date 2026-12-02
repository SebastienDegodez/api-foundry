// The HTTP resources of Foundry, asked in the person's language. A refusal is
// thrown with the message Foundry wrote for it.
export function foundry(base, language) {
  async function ask(path, options = {}) {
    const headers = { Accept: 'application/json', 'Accept-Language': language(), ...(options.headers ?? {}) };
    const response = await fetch(`${base}${path}`, { ...options, headers });
    const body = await response.json().catch(() => ({}));
    if (!response.ok) {
      throw new Error(body.message || response.statusText);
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
