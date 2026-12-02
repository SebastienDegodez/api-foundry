import { authorization } from './session.js';

// A download inside a host page (E5.6): a link to Foundry is another origin,
// where the browser would arrive without the host's session. The file is
// fetched with the bearer token instead, then saved under the name Foundry
// gives it (Content-Disposition), so the person never leaves the host nor
// signs in again.
export async function saveWithSession(url, token, page = document, fetchFile = fetch) {
  const response = await fetchFile(url, { headers: authorization(token) });
  if (!response.ok) {
    throw new Error(response.statusText);
  }
  const href = URL.createObjectURL(await response.blob());
  const link = page.createElement('a');
  link.href = href;
  link.download = fileName(response.headers.get('Content-Disposition'), url);
  link.click();
  URL.revokeObjectURL(href);
}

export function fileName(disposition, url) {
  const named = /filename="?([^";]+)"?/.exec(disposition ?? '');
  return named ? named[1] : new URL(url, 'http://host.invalid').pathname.split('/').filter(Boolean).pop();
}
