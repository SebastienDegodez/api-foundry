import { describe, expect, it, vi } from 'vitest';
import { fileName, saveWithSession } from './download.js';

describe('a download inside a host page (E5.6)', () => {
  it('fetches the file with the bearer token and saves it under Foundry\'s name', async () => {
    const clicked = [];
    const page = { createElement: () => ({ click() { clicked.push({ href: this.href, download: this.download }); } }) };
    const fetchFile = vi.fn(async () => ({ ok: true, blob: async () => new Blob(['zip']),
      headers: new Map([['Content-Disposition', 'attachment; filename="api-pastry-2.0-examples.zip"']]) }));
    await saveWithSession('https://foundry.test/api/proposals/p/archive', 'token-of-claire', page, fetchFile);
    expect(fetchFile).toHaveBeenCalledWith('https://foundry.test/api/proposals/p/archive',
      { headers: { Authorization: 'Bearer token-of-claire' } });
    expect(clicked).toHaveLength(1);
    expect(clicked[0].download).toBe('api-pastry-2.0-examples.zip');
    expect(clicked[0].href).toMatch(/^blob:/);
  });

  it('refuses a file Foundry refuses', async () => {
    const fetchFile = async () => ({ ok: false, statusText: 'Unauthorized' });
    await expect(saveWithSession('/x', 't', {}, fetchFile)).rejects.toThrow('Unauthorized');
  });

  it('names the file after the link when Foundry gives no name', () => {
    expect(fileName('attachment; filename=order.zip', '/a/b')).toBe('order.zip');
    expect(fileName(null, 'https://foundry.test/api/proposals/p/archive')).toBe('archive');
  });
});
