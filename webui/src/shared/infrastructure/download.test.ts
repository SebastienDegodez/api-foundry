import { describe, expect, it, vi } from 'vitest';
import { fileName, saveText, saveWithSession } from './download';

describe('a download inside a host page (E5.6)', () => {
  it('fetches the file with the bearer token and saves it under Foundry\'s name', async () => {
    const clicked: { href: string; download: string }[] = [];
    const page = {
      createElement: () => ({
        href: '',
        download: '',
        click() {
          clicked.push({ href: this.href, download: this.download });
        }
      })
    };
    const fetchFile = vi.fn(async () => ({
      ok: true,
      statusText: 'OK',
      json: async () => ({}), blob: async () => new Blob(['zip']),
      headers: new Map([['Content-Disposition', 'attachment; filename="api-pastry-2.0-examples.zip"']])
    }));
    await saveWithSession('https://foundry.test/api/proposals/p/archive', 'token-of-claire', undefined, page, fetchFile);
    expect(fetchFile).toHaveBeenCalledWith('https://foundry.test/api/proposals/p/archive',
      { headers: { Authorization: 'Bearer token-of-claire' } });
    expect(clicked).toHaveLength(1);
    expect(clicked[0]?.download).toBe('api-pastry-2.0-examples.zip');
    expect(clicked[0]?.href).toMatch(/^blob:/);
  });

  it('names the team space the person works in', async () => {
    const fetchFile = vi.fn(async () => ({ ok: true, statusText: 'OK', json: async () => ({}), blob: async () => new Blob(['zip']), headers: new Map() }));
    await saveWithSession('https://foundry.test/a', 't', 'checkout-team', { createElement: () => ({ href: '', download: '', click() {} }) }, fetchFile);
    expect(fetchFile).toHaveBeenCalledWith('https://foundry.test/a', { headers: { Authorization: 'Bearer t', 'Foundry-Team-Space': 'checkout-team' } });
  });

  it('refuses a file Foundry refuses', async () => {
    const fetchFile = async () => ({ ok: false, statusText: 'Unauthorized', blob: async () => new Blob([]), json: async () => Promise.reject(new SyntaxError('no JSON')), headers: new Map() });
    await expect(saveWithSession('/x', 't', 'checkout-team', { createElement: () => ({ href: '', download: '', click() {} }) }, fetchFile))
      .rejects.toThrow('Unauthorized');
  });

  it('says why Foundry refuses the file, in the words of its reason', async () => {
    const answer = { detail: 'CatalogueContractUnavailable', reason: 'CatalogueContractUnavailable', parameters: ['acme-payments'] };
    const fetchFile = async () => ({ ok: false, statusText: '', blob: async () => new Blob([]), json: async () => answer, headers: new Map() });
    await expect(saveWithSession('/x', 't', undefined, { createElement: () => ({ href: '', download: '', click() {} }) }, fetchFile))
      .rejects.toMatchObject({ reason: 'CatalogueContractUnavailable', parameters: ['acme-payments'] });
  });

  it('names the file after the link when Foundry gives no name', () => {
    expect(fileName('attachment; filename=order.zip', '/a/b')).toBe('order.zip');
    expect(fileName(null, 'https://foundry.test/api/proposals/p/archive')).toBe('archive');
  });

  it('saves a text the page holds under the name given', async () => {
    const clicked: { href: string; download: string }[] = [];
    const page = { createElement: () => ({ href: '', download: '', click() { clicked.push({ href: this.href, download: this.download }); } }) };
    saveText('openapi: 3.0.3', 'order-api.yaml', 'application/yaml', page);
    expect(clicked).toHaveLength(1);
    expect(clicked[0]?.download).toBe('order-api.yaml');
    expect(clicked[0]?.href).toMatch(/^blob:/);
  });
});
