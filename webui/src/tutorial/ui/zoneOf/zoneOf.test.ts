import { afterEach, describe, expect, it } from 'vitest';
import { zoneOf } from './zoneOf';

afterEach(() => {
  document.body.innerHTML = '';
});

const ids = (id: string) => {
  const zone = zoneOf(document, id);
  return zone ? [zone.block.id, zone.element.id] : null;
};

describe('zoneOf', () => {
  it('takes the region a heading names, its content with it, as block and frame', () => {
    document.body.innerHTML = '<section id="microcks" aria-labelledby="microcks-title"><div><h3 id="microcks-title">Microcks</h3></div><input></section>';
    expect(ids('microcks-title')).toEqual(['microcks', 'microcks']);
  });

  it('takes the section around a heading no region cites', () => {
    document.body.innerHTML = '<article id="card"><h4 id="why-heading">Why</h4><p>Because</p></article>';
    expect(ids('why-heading')).toEqual(['card', 'card']);
  });

  it('frames a control inside the card that holds it', () => {
    document.body.innerHTML = '<section id="card"><h4>1 · Contract</h4><fieldset><select id="microcks-api"></select></fieldset></section>';
    expect(ids('microcks-api')).toEqual(['card', 'microcks-api']);
  });

  it('frames a control in its largest container that fits the limit when its section is too tall', () => {
    document.body.innerHTML = '<section id="page"><div id="actions"><button id="generate">Generate</button></div><p>…</p></section>';
    const heights: Record<string, number> = { page: 2000, actions: 60, generate: 40 };
    for (const element of document.querySelectorAll<HTMLElement>('[id]')) {
      element.getBoundingClientRect = () => ({ height: heights[element.id] ?? 0 } as DOMRect);
    }
    expect(zoneOf(document, 'generate', 500)?.block.id).toBe('actions');
    expect(zoneOf(document, 'generate')?.block.id).toBe('page');
  });

  it('keeps an element outside any section alone, and finds nothing for an id absent', () => {
    document.body.innerHTML = '<div><h2 id="lone">Lone</h2><button id="go">Go</button></div>';
    expect(ids('lone')).toEqual(['lone', 'lone']);
    expect(ids('go')).toEqual(['go', 'go']);
    expect(ids('missing')).toBeNull();
  });
});
