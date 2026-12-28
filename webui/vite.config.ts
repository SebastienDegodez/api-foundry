import { readFileSync } from 'node:fs';

import react from '@vitejs/plugin-react';
import type { ProxyOptions } from 'vite';
import { defineConfig } from 'vitest/config';

// The policy Foundry serves the page with (src/Foundry.Api/Security/BrowserProtection.cs), which a test of Foundry holds to
// this file: the Playwright journeys run under it, so that a screen it would break fails there first. Read by the preview
// only: the image builds the page from webui/ alone.
const pagePolicy = () =>
  readFileSync(new URL('../tests/Resources/reference/web-page/content-security-policy.txt', import.meta.url), 'utf8').trim();

// Two builds (npm run build):
//  1. the standalone shell: index.html and its bundle, in dist/;
//  2. `--mode component`: the custom element <microcks-foundry> alone, one ES file with its CSS inlined, in
//     dist/component/microcks-foundry.js, for a host page such as Microcks.
export default defineConfig(({ mode, isPreview }) => {
  // /api, and /bff which signs people in, go to FOUNDRY_API (default http://localhost:8080). The Playwright run sets FOUNDRY_API_MOCK to the
  // mock endpoint of Microcks (http://host:port/rest/<API>/<version>): /api/x then goes to <endpoint>/api/x.
  const mock = process.env.FOUNDRY_API_MOCK;
  // /bff keeps the address the browser used: the provider sends the person back to it.
  const foundry = process.env.FOUNDRY_API ?? 'http://localhost:8080';
  const proxy: Record<string, string | ProxyOptions> = mock
    ? {
        '/api': {
          target: new URL(mock).origin,
          changeOrigin: true,
          rewrite: (path: string) => `${new URL(mock).pathname.replace(/\/$/, '')}${path}`
        }
      }
    : { '/api': foundry, '/bff': { target: foundry, changeOrigin: false } };
  const component = mode === 'component';
  return {
    plugins: [react()],
    publicDir: component ? false : 'public',
    define: component ? { 'process.env.NODE_ENV': JSON.stringify('production') } : {},
    server: { proxy },
    preview: { proxy, headers: isPreview ? { 'Content-Security-Policy': pagePolicy(), 'X-Content-Type-Options': 'nosniff' } : {} },
    build: component
      ? {
          outDir: 'dist/component',
          emptyOutDir: true,
          lib: { entry: 'src/element/main.ts', formats: ['es'], fileName: () => 'microcks-foundry.js' }
        }
      : { outDir: 'dist', emptyOutDir: true },
    test: {
      environment: 'jsdom',
      css: true,
      include: ['src/**/*.test.{ts,tsx}'],
      // lcov for SonarQube Cloud (npm run test:coverage, in CI).
      coverage: {
        provider: 'v8',
        reporter: ['text-summary', 'lcov'],
        include: ['src/**/*.{ts,tsx}'],
        exclude: ['src/**/*.test.{ts,tsx}']
      }
    }
  };
});
