import type { Page } from '@playwright/test';

export type Person = { id: string; name: string; email: string; groups: string[]; provider: string; logoutUrl: string };

export const NADIA: Person = { id: 'f1e2', name: 'Nadia Platform', email: 'nadia@example.org', groups: ['payments-team'], provider: 'oidc', logoutUrl: '/bff/logout?sid=42' };
export const KARIM: Person = { ...NADIA, id: 'a3b4', name: 'Karim Alaoui', email: 'karim@example.org' };

// Foundry's answer to the page that asks who is signed in: this person, or no one. The sign-in itself, on a real Keycloak, is
// proven on the server (BrowserSessionTest).
export async function signedInAs(page: Page, person: Person | null) {
  await page.route('**/bff/user', route =>
    person
      ? route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(person) })
      : route.fulfill({ status: 401, body: '' }));
}
