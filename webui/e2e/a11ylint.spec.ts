import { audit, expect, test } from './a11ylint';

// The RGAA check itself (a11ylint.ts): on a page of its own, beside the one the journey leaves to the check, it must
// find what breaks each rule it runs, through a shadow root too, and nothing on what the page does right.
test('the RGAA check finds an image, a link, a field, a heading and a contrast that break the rules', async ({ context }) => {
  const broken = await context.newPage();
  await broken.goto('/');
  await broken.evaluate(() => {
    const zone = document.createElement('div');
    zone.innerHTML = `
      <h2>Zone</h2><h5>Too deep</h5>
      <img src="data:image/gif;base64,R0lGODlhAQABAAAAACw=">
      <img src="data:image/gif;base64,R0lGODlhAQABAAAAACw=" alt="">
      <a href="/somewhere"></a>
      <p>Faint text</p>`;
    // Set by script: the policy of the page refuses a style written in the markup.
    Object.assign(zone.querySelector('p')!.style, { color: '#777', background: '#888' });
    const host = document.createElement('div');
    host.attachShadow({ mode: 'open' }).innerHTML = '<input id="nameless"><label>Named <input></label>';
    document.body.append(zone, host);
  });

  const { findings } = await audit(broken);
  await broken.close();

  const rules = (element: string) => findings.filter(finding => finding.element.includes(element)).map(finding => finding.rule);
  expect(rules('<h5>Too deep</h5>')).toEqual(['RGAA - 9.1.1']);
  expect(rules('<img src="data:image/gif;base64,R0lGODlhAQABAAAAACw=">')).toEqual(['RGAA - 1.1.1']);
  expect(rules('<a href="/somewhere">')).toEqual(['RGAA - 6.2.1']);
  expect(rules('Faint text')).toEqual(['RGAA - 3.2.1']);
  expect(rules('<input id="nameless">')).toEqual(['RGAA - 11.1.1']);
  // A decorative image (empty alt) and a field its label holds are right.
  expect(rules('alt=""')).toEqual([]);
  expect(findings.filter(finding => finding.element === '<input>')).toEqual([]);
});
