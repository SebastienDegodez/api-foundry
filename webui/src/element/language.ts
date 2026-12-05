// The language of the element (E5.6, §11 Langues): its lang attribute, set by the Foundry shell or by any host; else
// the host page's <html lang>; else the browser's; else English.
export function languageOf(own: string | null, hostLanguage: string, browserLanguage: string): string {
  return own || hostLanguage || browserLanguage || 'en';
}
