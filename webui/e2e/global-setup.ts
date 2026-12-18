import { spawn, type ChildProcess } from 'node:child_process';
import path from 'node:path';
import { rm } from 'node:fs/promises';

import { MicrocksContainer } from '@microcks/microcks-testcontainers';
import { REPORT } from './a11ylint';

const PORT = 4173;
const FRONT = `http://localhost:${PORT}`;

// One Microcks uber container per run, serving the contract of the Foundry endpoints, then the built page behind
// `vite preview`, its /api proxied to the mock endpoint (see vite.config.ts).
export default async function globalSetup() {
  // A fresh RGAA audit for each run (a11ylint.ts appends to it).
  await rm(path.dirname(REPORT), { recursive: true, force: true });
  const microcks = await new MicrocksContainer('quay.io/microcks/microcks-uber:1.16.0-native')
    // The Docker VM's disk may be full: Tomcat's temp dir then lives in memory.
    .withTmpFs({ '/tmp': 'rw' })
    .withMainArtifacts([path.resolve('e2e/foundry-api.yaml')])
    .start();
  const mock = microcks.getRestMockEndpoint('FoundryApi', '1.0.0');
  const front: ChildProcess = spawn(
    process.execPath,
    [path.resolve('node_modules/vite/bin/vite.js'), 'preview', '--port', String(PORT), '--strictPort'],
    { env: { ...process.env, FOUNDRY_API_MOCK: mock }, stdio: 'inherit' }
  );
  process.env.FOUNDRY_PREVIEW_URL = FRONT;
  process.env.FOUNDRY_MOCK_ENDPOINT = mock;
  try {
    await until(`${FRONT}/api/proposals/open`);
  } catch (error) {
    front.kill();
    await microcks.stop();
    throw error;
  }
  return async () => {
    front.kill();
    await microcks.stop();
  };
}

async function until(url: string) {
  for (let tries = 0; tries < 120; tries += 1) {
    if (await fetch(url).then(response => response.ok, () => false)) return;
    await new Promise(resolve => setTimeout(resolve, 500));
  }
  throw new Error(`${url} did not answer`);
}
