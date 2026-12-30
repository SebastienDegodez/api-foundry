import { act } from '@testing-library/react';
import { afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { defineFoundryElement, type MicrocksFoundryElement } from './MicrocksFoundryElement';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const asked: { url: string; language: string | undefined; authorization: string | undefined }[] = [];

beforeAll(() => {
  vi.stubGlobal('fetch', async (url: string, init: { headers: Record<string, string> }) => {
    asked.push({ url, language: init.headers['Accept-Language'], authorization: init.headers.Authorization });
    const body = url.endsWith('/api/messages')
      ? { messages: { 'ui.overview.waiting': init.headers['Accept-Language'] === 'fr' ? 'En attente de votre décision' : 'Waiting for your decision' },
          language: init.headers['Accept-Language'] }
      : url.endsWith('/apis') ? [] : url.endsWith('/api/audits') ? { ruleset: '', disabledRules: [], contracts: [], types: [], unreached: [], unreadable: [] } : url.endsWith('/api/agent-findings') ? { findings: [] } : { entries: [], changes: [] };
    return { ok: true, status: 200, json: async () => body };
  });
  defineFoundryElement();
});

// The first screen of the team, which reads little: everybody else arrives on the catalogue.
beforeEach(() => window.history.replaceState(null, '', '/#overview'));

afterEach(() => {
  document.body.innerHTML = '';
  asked.length = 0;
});

async function mount(attributes: Record<string, string>): Promise<MicrocksFoundryElement> {
  const element = document.createElement('microcks-foundry') as MicrocksFoundryElement;
  Object.entries(attributes).forEach(([name, value]) => element.setAttribute(name, value));
  await act(async () => {
    document.body.append(element);
  });
  return element;
}

const settle = () => act(async () => { await new Promise(resolve => setTimeout(resolve, 0)); });

describe('<microcks-foundry>', () => {
  it('signs its calls in with the token of the session its host page gives', async () => {
    const element = document.createElement('microcks-foundry') as MicrocksFoundryElement;
    element.session = async () => 'token-of-the-host';
    await act(async () => {
      document.body.append(element);
    });
    await settle();
    expect(asked.length).toBeGreaterThan(0);
    expect(asked.every(call => call.authorization === 'Bearer token-of-the-host')).toBe(true);
  });

  it('renders the overview title, from the labels the API serves, in a shadow root', async () => {
    const element = await mount({ lang: 'en', theme: 'paper', base: 'http://foundry' });
    await settle();
    expect(element.shadowRoot).not.toBeNull();
    expect(element.shadowRoot?.querySelector('#waiting-title')?.textContent).toBe('Waiting for your decision');
    expect(asked.some(call => call.url === 'http://foundry/api/messages')).toBe(true);
  });

  it('asks its labels again when its lang attribute changes', async () => {
    const element = await mount({ lang: 'en' });
    await settle();
    await act(async () => element.setAttribute('lang', 'fr'));
    await settle();
    expect(element.shadowRoot?.querySelector('#waiting-title')?.textContent).toBe('En attente de votre décision');
    expect(asked.filter(call => call.url.endsWith('/api/messages')).map(call => call.language)).toContain('fr');
  });

  it('carries the theme attribute for its :host rules and adopts its styles', async () => {
    const element = await mount({ theme: 'deep-ink', lang: 'en' });
    expect(element.getAttribute('theme')).toBe('deep-ink');
    expect(element.shadowRoot?.adoptedStyleSheets?.length || element.shadowRoot?.querySelector('style')).toBeTruthy();
  });
});
