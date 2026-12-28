import { cleanup, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it } from 'vitest';
import { GuideMarkdown } from './GuideMarkdown';

afterEach(cleanup);

const shown = (text: string) => render(<GuideMarkdown text={text} label={key => key} />).container;

describe('GuideMarkdown', () => {
  it('lays out the headings under the title of the page, the lists, the tables and the blocks of code', () => {
    const page = shown('# Premier remboursement\n\n## Avant\n\n1. Créez un paiement\n2. Notez `paymentId`\n\n```sh\ncurl -X POST /refunds\n```\n\n| Champ | Sens |\n|---|---|\n| amount | en centimes |\n');
    expect(screen.getByRole('heading', { level: 3, name: 'Premier remboursement' })).toBeTruthy();
    expect(screen.getByRole('heading', { level: 4, name: 'Avant' })).toBeTruthy();
    expect(screen.getAllByRole('listitem').map(item => item.textContent)).toEqual(['Créez un paiement', 'Notez paymentId']);
    expect(screen.getByRole('columnheader', { name: 'Champ' })).toBeTruthy();
    expect(page.querySelector('pre')?.textContent).toBe('curl -X POST /refunds\n');
  });

  it('runs nothing of a hostile guide: its HTML is read as text, no address of a script is kept and nothing is asked of another site', () => {
    const page = shown([
      '# Guide', '<script>window.hacked = true</script>', 'Un <b onclick="hacked()">mot</b> et <img src=x onerror="hacked()">.', '<iframe src="https://evil.example"></iframe>',
      '[clic](javascript:hacked()) [ici](JaVaScRiPt:hacked()) [là](data:text/html,hacked) <javascript:hacked()>', '![suivi](https://evil.example/pixel.png)', '![](https://evil.example/pixel.png)',
      '<style>body { display: none }</style>', '<form action="https://evil.example"><input name="password"></form>'
    ].join('\n\n'));
    expect(page.querySelectorAll('script, iframe, img, style, form, input, b, [onclick], [onerror], [src], [style], a')).toHaveLength(0);
    expect(page.textContent).toContain('<script>window.hacked = true</script>');
    expect(page.textContent).toContain('<b onclick="hacked()">mot</b>');
    expect((window as { hacked?: boolean }).hacked).toBeUndefined();
  });

  it('gives the alternative text of an image in its place', () => {
    shown('![Schéma du remboursement](schema.png)');
    expect(screen.getByText('Schéma du remboursement')).toBeTruthy();
    expect(screen.queryByRole('img')).toBeNull();
  });

  it('opens another site in a tab of its own, and leaves a link of the repository as text', () => {
    shown('[la norme](https://acme.example/norme) puis [la suite](02-suite.md)');
    const link = screen.getByRole('link', { name: 'la norme' });
    expect([link.getAttribute('href'), link.getAttribute('target'), link.getAttribute('rel')]).toEqual(['https://acme.example/norme', '_blank', 'noopener noreferrer']);
    expect(screen.getAllByRole('link')).toHaveLength(1);
    expect(screen.getByText('la suite')).toBeTruthy();
  });

  it('reads the boxes of a list of tasks and names its footnotes in the language of the page', () => {
    shown('- [x] créer\n- [ ] rembourser[^1]\n\n[^1]: en entier\n');
    expect(screen.getAllByRole('listitem').slice(0, 2).map(item => item.textContent?.trim())).toEqual(['☑ créer', '☐ rembourser1']);
    expect(screen.getByRole('heading', { name: 'ui.guides.footnotes' })).toBeTruthy();
  });
});
