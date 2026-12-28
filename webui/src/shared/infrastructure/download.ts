import { refusalOf } from './problem';
import { authorization } from './session';

// A download inside a host page (E5.6): a link to Foundry is another origin, where the browser would arrive without the
// host's session. The file is fetched with the bearer token instead, then saved under the name Foundry gives it
// (Content-Disposition), so the person never leaves the host nor signs in again.
type Page = { createElement(tag: string): { href: string; download: string; click(): void } };
type FetchFile = (url: string, init: { headers: Record<string, string> }) => Promise<{
  ok: boolean;
  statusText: string;
  blob(): Promise<Blob>;
  json(): Promise<unknown>;
  headers: { get(name: string): string | null | undefined };
}>;

export async function saveWithSession(
  url: string,
  token: string | null,
  teamSpace?: string,
  page: Page = document as unknown as Page,
  fetchFile: FetchFile = fetch as unknown as FetchFile
): Promise<void> {
  const response = await fetchFile(url, { headers: authorization(token, teamSpace) });
  if (!response.ok) {
    throw refusalOf(response.statusText, (await response.json().catch(() => ({}))) as Record<string, unknown>);
  }
  const href = URL.createObjectURL(await response.blob());
  const link = page.createElement('a');
  link.href = href;
  link.download = fileName(response.headers.get('Content-Disposition'), url);
  link.click();
  URL.revokeObjectURL(href);
}

export function fileName(disposition: string | null | undefined, url: string): string {
  const named = /filename="?([^";]+)"?/.exec(disposition ?? '');
  return named?.[1] ?? new URL(url, 'https://host.invalid').pathname.split('/').filter(Boolean).pop() ?? '';
}

// A text the page holds (the corrected contract of a preview) saved under the name given, without leaving the page.
export function saveText(
  text: string,
  name: string,
  type: string,
  page: Page = document as unknown as Page
): void {
  const href = URL.createObjectURL(new Blob([text], { type }));
  const link = page.createElement('a');
  link.href = href;
  link.download = name;
  link.click();
  URL.revokeObjectURL(href);
}
