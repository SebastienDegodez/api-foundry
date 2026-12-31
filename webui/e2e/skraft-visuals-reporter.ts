// Lists the screenshots a journey left under skraft-visuals/, in skraft-visuals/manifest.json: the pull request shows them.
import { mkdirSync, writeFileSync } from 'node:fs';
import { relative, resolve } from 'node:path';
import type { Reporter, TestCase, TestResult } from '@playwright/test/reporter';

export default class SkraftVisuals implements Reporter {
  private readonly screenshots: Array<{ title: string; theme: string; path: string; scenario?: string }> = [];

  onTestEnd(test: TestCase, result: TestResult) {
    const theme = test.parent.project()?.name ?? '';
    const scenario = /^S\d+\b/.exec(test.title)?.[0];
    for (const { name, path, contentType } of result.attachments) {
      const shown = path ? relative(process.cwd(), resolve(path)).replaceAll('\\', '/') : '';
      if (contentType === 'image/png' && shown.startsWith('skraft-visuals/')) {
        this.screenshots.push({ title: name, theme, path: shown, ...(scenario ? { scenario } : {}) });
      }
    }
  }

  onEnd() {
    mkdirSync('skraft-visuals', { recursive: true });
    writeFileSync('skraft-visuals/manifest.json', JSON.stringify({ screenshots: this.screenshots }, null, 2));
  }
}
