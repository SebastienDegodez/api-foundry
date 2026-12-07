import { createElement, useLayoutEffect } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type TeamSettings } from '../shared/kernel/foundry';
import type { FoundryApi } from '../shared/infrastructure/FoundryApi';
import { fakeFoundryApi } from '../testing/fakeFoundryApi';
import { withoutAct } from '../testing/withoutAct';
import { useTeamSpace } from './useTeamSpace';

describe('useTeamSpace', () => {
  it('drops the refusal of the previous API answered between the render of a new API and its effects', async () => {
    let refuse!: (reason: unknown) => void;
    const old = fakeFoundryApi({ teamSpace: () => new Promise<TeamSettings>((_, fail) => { refuse = fail; }) });
    const next = fakeFoundryApi({ teamSpace: () => new Promise<TeamSettings>(() => {}) });
    const onRefusal = vi.fn();
    const Probe = ({ api }: { api: FoundryApi }) => {
      useTeamSpace(api, false, onRefusal);
      useLayoutEffect(() => {
        if (api === next) {
          refuse(new FoundryRefusal('Not yours', 'NotYours', ['acme']));
        }
      }, [api]);
      return null;
    };
    await withoutAct(async ({ render }) => {
      await render(createElement(Probe, { api: old }));
      await render(createElement(Probe, { api: next }));
    });
    expect(onRefusal).not.toHaveBeenCalled();
  });
});
