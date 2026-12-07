import { act, cleanup, fireEvent, render, renderHook, screen, waitFor } from '@testing-library/react';
import { useLayoutEffect } from 'react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { FoundryRefusal, type PathPatterns } from '../../shared/application/FoundryApi';
import { fakeFoundryApi } from '../../testing/fakeFoundryApi';
import { withoutAct } from '../../testing/withoutAct';
import { PathPatternsView } from './PathPatternsView';
import { usePathPatternsViewModel } from './usePathPatternsViewModel';

(globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean }).IS_REACT_ACT_ENVIRONMENT = true;

const labels = {
  'ui.sources.patterns.algorithm': 'Named by {0}',
  'ui.sources.patterns.unreached.git': 'git did not answer',
  'ui.sources.patterns.origin.contract': 'contract {0}',
  'ui.sources.patterns.origin.previous-segment': 'segment before: {0}',
  'ui.sources.patterns.origin.previous-segment.none': 'no segment before',
  'ui.sources.patterns.status.proposed': 'To confirm',
  'ui.sources.patterns.status.confirmed': 'Confirmed',
  'ui.sources.patterns.status.corrected': 'Corrected',
  'ui.sources.patterns.confirm': 'Confirm',
  'ui.sources.patterns.confirmOf': 'Confirm {0}',
  'ui.sources.patterns.correct': 'Correct',
  'ui.sources.patterns.correctOf': 'Correct {0}',
  'ui.sources.patterns.corrected': 'Pattern for {0}',
  'ui.sources.patterns.hidden': '{0} patterns not listed',
  'ui.sources.patterns.journal.confirmed': '{0} confirmed {1}',
  'ui.sources.patterns.journal.corrected': '{0} corrected {1} into {2}',
  'ui.sources.patterns.save': 'Save',
  'ui.sources.patterns.cancel': 'Cancel',
  'ui.refusal.PathPatternInvalid': 'Not a pattern: {0}'
};

const patterns = (overrides: Partial<PathPatterns> = {}): PathPatterns => ({
  algorithm: 'path.naming v2',
  patterns: [
    {
      pattern: '/payments/{paymentId}', status: 'proposed', calls: 12, observed: ['/payments/pay-1', '/payments/pay-2'],
      parameters: [{ name: 'paymentId', origin: 'contract', detail: 'Acme Payments API 1.0.0' }]
    },
    { pattern: '/refunds/{id}', status: 'confirmed', calls: 3, observed: ['/refunds/r-1'], parameters: [{ name: 'id', origin: 'previous-segment', detail: '' }] },
    { pattern: '/health', status: 'corrected', calls: 40, observed: ['/health'], parameters: [] }
  ],
  hidden: 2, unreached: ['git'],
  decisions: [{ decision: 'confirmed', pattern: '/refunds/{id}', corrected: null, decider: 'karim', decidedAt: '2026-04-02T09:30:15.250Z' }],
  ...overrides
});

function deferred<T>() {
  let resolve!: (value: T) => void;
  let reject!: (reason: unknown) => void;
  const promise = new Promise<T>((done, fail) => { resolve = done; reject = fail; });
  return { promise, resolve, reject };
}

function setup(overrides: Parameters<typeof fakeFoundryApi>[0] = {}) {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ pathPatterns: async () => patterns(), ...overrides });
  // What each committed render showed, with the API it was given.
  const committed: { api: typeof api; patterns: string[] }[] = [];
  const hook = renderHook((props: { api: typeof api }) => {
    const viewModel = usePathPatternsViewModel({ api: props.api, labels, onRefusal });
    useLayoutEffect(() => {
      committed.push({ api: props.api, patterns: viewModel.table?.rows.map(each => each.pattern) ?? [] });
    });
    return viewModel;
  }, { initialProps: { api } });
  return { ...hook, api, onRefusal, committed };
}

const ready = (hook: ReturnType<typeof setup>) => waitFor(() => expect(hook.result.current.table).not.toBeNull());
const row = (hook: ReturnType<typeof setup>, pattern: string) => hook.result.current.table!.rows.find(each => each.pattern === pattern)!;

// The screen of the zone, drawn with its real View: the focus lives in the DOM.
function Zone({ api, onRefusal }: { api: ReturnType<typeof fakeFoundryApi>; onRefusal: () => void }) {
  return <PathPatternsView viewModel={usePathPatternsViewModel({ api, labels, onRefusal })} />;
}
const drawn = (overrides: Parameters<typeof fakeFoundryApi>[0] = {}) => {
  const onRefusal = vi.fn();
  const api = fakeFoundryApi({ pathPatterns: async () => patterns(), ...overrides });
  const view = render(<Zone api={api} onRefusal={onRefusal} />);
  return { ...view, api, onRefusal };
};

// Starts something outside act and waits, task after task, for the element it draws: React then draws and runs the
// effects of each commit in tasks of its own, as in a browser.
async function outsideAct(start: () => () => HTMLElement | null, tasks = 200): Promise<HTMLElement> {
  const environment = globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean };
  const before = environment.IS_REACT_ACT_ENVIRONMENT;
  environment.IS_REACT_ACT_ENVIRONMENT = false;
  try {
    const find = start();
    for (let task = 0; task < tasks; task += 1) {
      const found = find();
      if (found) {
        return found;
      }
      await new Promise(done => setTimeout(done, 0));
    }
    throw new Error(`nothing drawn after ${tasks} tasks`);
  } finally {
    environment.IS_REACT_ACT_ENVIRONMENT = before;
  }
}

afterEach(cleanup);

describe('usePathPatternsViewModel', () => {
  it('writes the patterns with the origin of each name, their status, the journal and what was not listed', async () => {
    const hook = setup();
    expect(hook.result.current.table).toBeNull();
    expect(hook.result.current.journal).toBeNull();
    expect(hook.result.current.none).toBe(false);
    await ready(hook);
    const vm = hook.result.current;
    expect(vm.algorithm).toBe('Named by path.naming v2');
    expect(vm.unreached).toEqual([{ key: 'git', text: 'git did not answer' }]);
    expect(vm.table?.hidden).toBe('2 patterns not listed');
    expect(vm.table?.rows.map(each => [each.key, each.parameters, each.calls, each.observed, each.status])).toEqual([
      ['/payments/{paymentId}', [{ key: 'paymentId', name: '{paymentId}', origin: 'contract Acme Payments API 1.0.0' }], '12', ['/payments/pay-1', '/payments/pay-2'], { kind: 'proposed', text: 'To confirm' }],
      ['/refunds/{id}', [{ key: 'id', name: '{id}', origin: 'no segment before' }], '3', ['/refunds/r-1'], { kind: 'confirmed', text: 'Confirmed' }],
      ['/health', [], '40', ['/health'], { kind: 'corrected', text: 'Corrected' }]
    ]);
    expect(vm.journal?.rows).toEqual([{ key: '1', text: 'karim confirmed /refunds/{id}', datetime: '2026-04-02T09:30:15.250Z', time: '2026-04-02 09:30:15 UTC' }]);
  });

  it('offers Confirm to a pattern still to confirm and Correct to every pattern but one a person kept fixed', async () => {
    const hook = setup();
    await ready(hook);
    expect(hook.result.current.table?.rows.map(each => [each.confirm?.ariaLabel ?? null, each.correct?.ariaLabel ?? null])).toEqual([
      ['Confirm /payments/{paymentId}', 'Correct /payments/{paymentId}'],
      [null, 'Correct /refunds/{id}'],
      [null, null]
    ]);
  });

  it('says there is no pattern, and the journal empty, when the traffic holds none', async () => {
    const hook = setup({ pathPatterns: async () => patterns({ patterns: [], decisions: [], hidden: 0 }) });
    await waitFor(() => expect(hook.result.current.none).toBe(true));
    expect(hook.result.current.table).toBeNull();
    expect(hook.result.current.journal).toEqual({ rows: [] });
  });

  it('shows a refusal of the first read in the shell and leaves no pattern', async () => {
    const hook = setup({ pathPatterns: async () => { throw new FoundryRefusal('Contract sources down'); } });
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ message: 'Contract sources down' })));
    expect(hook.result.current.table).toBeNull();
    expect(hook.result.current.none).toBe(false);
  });

  it('confirms the pattern of the row, shows the patterns as they now read and clears the refusal', async () => {
    const confirmPathPattern = vi.fn(async () => patterns({ patterns: [{ ...patterns().patterns[0]!, status: 'confirmed' }], hidden: 0 }));
    const hook = setup({ confirmPathPattern });
    await ready(hook);
    act(() => row(hook, '/payments/{paymentId}').confirm?.run());
    expect(row(hook, '/payments/{paymentId}').confirm?.disabled).toBe(true);
    await waitFor(() => expect(hook.result.current.table?.rows).toHaveLength(1));
    expect(confirmPathPattern).toHaveBeenCalledWith('/payments/{paymentId}');
    expect(hook.result.current.table?.rows[0]?.status.kind).toBe('confirmed');
    expect(hook.result.current.table?.rows[0]?.correct?.disabled).toBe(false);
    expect(hook.onRefusal).toHaveBeenLastCalledWith(null);
  });

  it('shows the refusal of a decision in the shell and enables the buttons again', async () => {
    const hook = setup({ confirmPathPattern: async () => { throw new FoundryRefusal('Journal full', 'PathDecisionsFull', [100]); } });
    await ready(hook);
    act(() => row(hook, '/payments/{paymentId}').confirm?.run());
    await waitFor(() => expect(hook.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'PathDecisionsFull', parameters: [100] })));
    await waitFor(() => expect(row(hook, '/payments/{paymentId}').confirm?.disabled).toBe(false));
    expect(row(hook, '/payments/{paymentId}').status.kind).toBe('proposed');
  });

  it('does not send a second decision while one is on its way', async () => {
    const answer = deferred<PathPatterns>();
    const confirmPathPattern = vi.fn(() => answer.promise);
    const hook = setup({ confirmPathPattern });
    await ready(hook);
    const confirm = row(hook, '/payments/{paymentId}').confirm!;
    act(() => { confirm.run(); confirm.run(); });
    expect(confirmPathPattern).toHaveBeenCalledTimes(1);
    answer.resolve(patterns());
    await waitFor(() => expect(row(hook, '/payments/{paymentId}').confirm?.disabled).toBe(false));
  });

  it('never shows the patterns of the previous API with a new one, not even for one render', async () => {
    const hook = setup();
    await ready(hook);
    const next = fakeFoundryApi({ pathPatterns: () => new Promise<PathPatterns>(() => {}) });
    hook.rerender({ api: next });
    expect(hook.committed.filter(each => each.api === next).map(each => each.patterns)).toEqual([[]]);
  });

  it('drops the patterns of the previous API answered between the render of a new API and its effects', async () => {
    const late = deferred<PathPatterns>();
    const old = fakeFoundryApi({ pathPatterns: () => late.promise });
    const next = fakeFoundryApi({ pathPatterns: () => new Promise<PathPatterns>(() => {}) });
    const shown: string[][] = [];
    const Probe = ({ api }: { api: typeof old }) => {
      const viewModel = usePathPatternsViewModel({ api, labels, onRefusal: vi.fn() });
      useLayoutEffect(() => {
        if (api === next) {
          late.resolve(patterns());
        }
      }, [api]);
      useLayoutEffect(() => {
        shown.push(viewModel.table?.rows.map(each => each.pattern) ?? []);
      });
      return null;
    };
    await withoutAct(async ({ render }) => {
      await render(<Probe api={old} />);
      await render(<Probe api={next} />);
    });
    expect(shown.length).toBeGreaterThan(1);
    expect(shown.flat()).toEqual([]);
  });

  it('drops the patterns of an API that is no longer the one shown, and a decision answered after the screen ended', async () => {
    const first = deferred<PathPatterns>();
    const hook = setup({ pathPatterns: () => first.promise });
    hook.rerender({ api: fakeFoundryApi({ pathPatterns: async () => patterns({ patterns: [patterns().patterns[2]!], hidden: 0 }) }) });
    await waitFor(() => expect(hook.result.current.table?.rows.map(each => each.pattern)).toEqual(['/health']));
    first.resolve(patterns());
    await new Promise(done => setTimeout(done, 0));
    expect(hook.result.current.table?.rows.map(each => each.pattern)).toEqual(['/health']);
    expect(hook.onRefusal).not.toHaveBeenCalled();

    const answer = deferred<PathPatterns>();
    const ended = setup({ confirmPathPattern: () => answer.promise });
    await ready(ended);
    act(() => row(ended, '/payments/{paymentId}').confirm?.run());
    ended.unmount();
    answer.reject(new FoundryRefusal('late'));
    await new Promise(done => setTimeout(done, 0));
    expect(ended.onRefusal).not.toHaveBeenCalled();
  });
});

describe('the correction of a pattern', () => {
  const open = async (name = 'Correct /payments/{paymentId}') => {
    await screen.findByRole('button', { name });
    fireEvent.click(screen.getByRole('button', { name }));
    return screen.findByLabelText('Pattern for /payments/{paymentId}') as Promise<HTMLInputElement>;
  };

  it('opens on the pattern, takes the focus, and sends what is typed for the pattern of that row', async () => {
    const correctPathPattern = vi.fn(async () => patterns({ patterns: [{ ...patterns().patterns[0]!, pattern: '/payments/history' }] }));
    const view = drawn({ correctPathPattern });
    const input = await open();
    expect(input.value).toBe('/payments/{paymentId}');
    expect(document.activeElement).toBe(input);
    fireEvent.change(input, { target: { value: ' /payments/history ' } });
    fireEvent.submit(input.closest('form')!);
    await waitFor(() => expect(view.container.querySelector('.correction')).toBeNull());
    expect(correctPathPattern).toHaveBeenCalledWith('/payments/{paymentId}', ' /payments/history ');
    expect(view.container.querySelector('tr[data-pattern="/payments/history"]')).not.toBeNull();
    // Saved: the focus goes to the first button of the row of the pattern corrected, in the commit that draws it.
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Confirm /payments/history' }));
  });

  it('takes the focus even when it is opened before React ran the effects of the patterns just drawn', async () => {
    // A busy browser: the patterns are drawn outside act, and the click comes before the effects of that commit.
    const read = deferred<PathPatterns>();
    drawn({ pathPatterns: () => read.promise });
    const opener = await outsideAct(() => {
      read.resolve(patterns());
      return () => screen.queryByRole('button', { name: 'Correct /payments/{paymentId}' });
    });
    fireEvent.click(opener);
    expect(document.activeElement).toBe(screen.getByLabelText('Pattern for /payments/{paymentId}'));
  });

  it('gives the focus back to the button that opened it when it is cancelled', async () => {
    const view = drawn();
    const input = await open();
    fireEvent.click(screen.getByRole('button', { name: 'Cancel' }));
    expect(view.container.querySelector('.correction')).toBeNull();
    expect(input.isConnected).toBe(false);
    expect(document.activeElement).toBe(screen.getByRole('button', { name: 'Correct /payments/{paymentId}' }));
  });

  it('gives the focus to the title when the button that opened it is gone', async () => {
    const correctPathPattern = vi.fn(async () => patterns({ patterns: [] , hidden: 0 }));
    const view = drawn({ correctPathPattern });
    const input = await open();
    fireEvent.submit(input.closest('form')!);
    await waitFor(() => expect(view.container.querySelector('.correction')).toBeNull());
    expect(document.activeElement).toBe(view.container.querySelector('#path-patterns-title'));
  });

  it('keeps the correction open, with its refusal in the shell, when Foundry refuses it', async () => {
    const view = drawn({ correctPathPattern: async () => { throw new FoundryRefusal('Not a pattern', 'PathPatternInvalid', ['x']); } });
    const input = await open();
    fireEvent.submit(input.closest('form')!);
    await waitFor(() => expect(view.onRefusal).toHaveBeenCalledWith(expect.objectContaining({ reason: 'PathPatternInvalid' })));
    expect(view.container.querySelector('.correction')).not.toBeNull();
  });

  it('shows the answer of a correction cancelled meanwhile, and opens another pattern afterwards', async () => {
    const answer = deferred<PathPatterns>();
    drawn({ correctPathPattern: () => answer.promise });
    const input = await open();
    fireEvent.submit(input.closest('form')!);
    fireEvent.click(screen.getByRole('button', { name: 'Cancel' }));
    answer.resolve(patterns());
    await waitFor(() => expect(screen.getByRole('button', { name: 'Correct /refunds/{id}' })).toHaveProperty('disabled', false));
    fireEvent.click(screen.getByRole('button', { name: 'Correct /refunds/{id}' }));
    expect(await screen.findByLabelText('Pattern for /refunds/{id}')).toBeTruthy();
  });

  it('keeps the correction open when the text was typed again after the save, the answer still being shown', async () => {
    const answer = deferred<PathPatterns>();
    drawn({ correctPathPattern: () => answer.promise });
    const input = await open();
    fireEvent.change(input, { target: { value: '/payments/history' } });
    fireEvent.submit(input.closest('form')!);
    fireEvent.change(input, { target: { value: '/payments/archive' } });
    answer.resolve(patterns({ hidden: 7 }));
    await waitFor(() => expect(screen.getByText('7 patterns not listed')).toBeTruthy());
    expect((screen.getByLabelText('Pattern for /payments/{paymentId}') as HTMLInputElement).value).toBe('/payments/archive');
  });

  it('closes the correction when the answer renamed the pattern retyped meanwhile', async () => {
    const answer = deferred<PathPatterns>();
    const view = drawn({ correctPathPattern: () => answer.promise });
    const input = await open();
    fireEvent.change(input, { target: { value: '/payments/history' } });
    fireEvent.submit(input.closest('form')!);
    fireEvent.change(input, { target: { value: '/payments/archive' } });
    answer.resolve(patterns({ patterns: [{ ...patterns().patterns[0]!, pattern: '/payments/history' }] }));
    await waitFor(() => expect(view.container.querySelector('tr[data-pattern="/payments/history"]')).not.toBeNull());
    expect(view.container.querySelector('.correction')).toBeNull();
  });

  it('keeps the correction open when another pattern is confirmed meanwhile', async () => {
    const confirmPathPattern = vi.fn(async () => patterns({ hidden: 5 }));
    const view = drawn({ confirmPathPattern });
    await open();
    // The buttons are disabled only while a decision is on its way: confirm the same row through its own button.
    fireEvent.click(screen.getByRole('button', { name: 'Confirm /payments/{paymentId}' }));
    await waitFor(() => expect(screen.getByText('5 patterns not listed')).toBeTruthy());
    expect(view.container.querySelector('.correction')).not.toBeNull();
  });
});
