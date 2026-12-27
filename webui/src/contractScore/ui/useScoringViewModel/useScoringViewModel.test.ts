import { act, renderHook, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { Scoring } from '../../../shared/kernel/foundry';
import { fakeFoundryApi } from '../../../testing/fakeFoundryApi';
import { useScoringViewModel } from './useScoringViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.score.scoring.toDo': 'La note de la version {0} arrive.',
  'ui.score.scoring.failed': 'Pas à jour',
  'ui.score.scoring.failed.none': 'Pas calculée',
  'ui.score.scoring.failed.why': '5 essais sur la version {0}.',
  'ui.score.scoring.last': 'Dernière note connue :',
  'ui.score.scoring.owner': 'L’équipe propriétaire peut relancer.',
  'ui.score.scoring.restart': 'Relancer'
};
const of = (state: Scoring['state'], canRestart = false): Scoring => ({ version: '1.1', state, canRestart });
const setup = (scoring: (name: string) => Promise<Scoring | null>, restartScoring: (name: string) => Promise<void> = async () => undefined, onRestarted: () => void = () => undefined) => {
  const api = fakeFoundryApi({ scoring, restartScoring });
  return renderHook(({ name }) => useScoringViewModel({ api, name, labels, onRestarted }), { initialProps: { name: 'claims-api' } });
};

describe('useScoringViewModel', () => {
  it.each([of('done'), of('verified'), null])('tells nothing of points that are those of the last contract (%o)', async answer => {
    const scoring = vi.fn(async () => answer);
    const hook = setup(scoring);
    await waitFor(() => expect(scoring).toHaveBeenCalledWith('claims-api'));
    await act(async () => undefined);
    expect(hook.result.current.note).toBeNull();
    hook.unmount();
  });

  it('tells nothing when the reading fails', async () => {
    const hook = setup(async () => Promise.reject(new Error('down')));
    await act(async () => undefined);
    expect(hook.result.current.note).toBeNull();
    hook.unmount();
  });

  it('says that the points of the last contract arrive', async () => {
    const hook = setup(async () => of('to-do'));
    await waitFor(() => expect(hook.result.current.note).toMatchObject({ text: 'La note de la version 1.1 arrive.', failed: null, refusal: null }));
    hook.unmount();
  });

  it('says that every attempt failed, and who may have it tried again (#1014 AC-04)', async () => {
    const hook = setup(async () => of('failed'));
    await waitFor(() => expect(hook.result.current.note).toMatchObject({
      text: '5 essais sur la version 1.1.', last: 'Dernière note connue :',
      failed: { outdated: 'Pas à jour', none: 'Pas calculée', owner: 'L’équipe propriétaire peut relancer.', restart: null }
    }));
    hook.unmount();
  });

  it('has it tried again for the owner team, then reads where it stands (#1014 AC-04)', async () => {
    let state = of('failed', true);
    let done = () => undefined as void;
    const restart = vi.fn(() => new Promise<void>(resolve => {
      done = () => {
        state = of('to-do');
        resolve();
      };
    }));
    const onRestarted = vi.fn();
    const hook = setup(async () => state, restart, onRestarted);
    await waitFor(() => expect(hook.result.current.note?.failed?.restart).toMatchObject({ text: 'Relancer', busy: false }));
    expect(hook.result.current.note?.failed?.owner).toBeNull();
    act(() => hook.result.current.note?.failed?.restart?.act());
    expect(hook.result.current.note?.failed?.restart?.busy).toBe(true);
    expect(onRestarted).not.toHaveBeenCalled();
    await act(async () => done());
    expect(restart).toHaveBeenCalledWith('claims-api');
    expect(hook.result.current.note).toMatchObject({ text: 'La note de la version 1.1 arrive.', failed: null });
    expect(onRestarted).toHaveBeenCalledOnce();
    hook.unmount();
  });

  it('says why it could not be asked, and lets the person ask again', async () => {
    const hook = setup(async () => of('failed', true), async () => Promise.reject(new Error('down')));
    await waitFor(() => expect(hook.result.current.note?.failed?.restart).toBeTruthy());
    await act(async () => hook.result.current.note?.failed?.restart?.act());
    expect(hook.result.current.note?.refusal).toBeTruthy();
    expect(hook.result.current.note?.failed?.restart?.busy).toBe(false);
    hook.unmount();
  });

  it('drops the answer about an API the person left', async () => {
    let answer: (scoring: Scoring) => void = () => undefined;
    const hook = setup(name => (name === 'claims-api' ? new Promise(resolve => {
      answer = resolve;
    }) : Promise.resolve(null)));
    hook.rerender({ name: 'quotes-api' });
    await act(async () => answer(of('failed')));
    expect(hook.result.current.note).toBeNull();
    hook.unmount();
  });
});
