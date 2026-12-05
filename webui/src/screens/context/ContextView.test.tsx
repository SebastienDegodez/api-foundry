import { cleanup, fireEvent, render } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ContextView } from './ContextView';
import type { ContextViewModel } from './useContextViewModel';

const noop = () => {};

type Zones = NonNullable<ContextViewModel['zones']>;
type Change = NonNullable<ContextViewModel['change']>;

const zones = (overrides: Partial<Zones> = {}): Zones => ({
  dictionaries: {
    rows: [
      { name: 'order-status.csv', field: 'order.status', values: '1 value', selected: true, pressed: true, ariaLabel: 'Edit order-status.csv', edit: noop },
      { name: 'currencies.csv', field: 'payment.currency', values: '3 values', selected: false, pressed: false, ariaLabel: 'Edit currencies.csv', edit: noop }
    ],
    editor: { heading: 'Content of order-status.csv', text: 'PENDING', setText: noop, preview: noop, disabled: false, cancel: noop, refused: null, flags: [] }
  },
  memory: {
    learned: {
      rows: [{ key: 'k1', field: 'customer.id', value: 'CUS-20931', seen: '3×', promoteLabel: 'Promote CUS-20931', discardLabel: 'Discard CUS-20931', promote: noop, discard: noop }],
      none: 'none learned', promoted: 'Promoted: customer.yaml'
    },
    traffic: {
      rows: [{ key: 'k2', field: 'order.status', value: 'SHIPPED', seen: '12×', dictionary: 'order-status.csv', promoteLabel: 'Promote SHIPPED', discardLabel: 'Discard SHIPPED', promote: noop, discard: noop }],
      none: 'none seen'
    },
    note: 'Discarded CUS-1 of customer.id', refused: 'Cannot discard'
  },
  skills: {
    noAi: true,
    list: {
      rows: [
        { key: 's1', name: 'refunds', agent: true, origin: 'Team', commit: 'at a41f9c2', commitTitle: 'a41f9c2e0d', description: 'Explains refunds' },
        { key: 's2', name: 'tone', agent: false, origin: 'Company', commit: null, commitTitle: '', description: 'Keeps a tone' }
      ],
      refused: [{ key: 'r1', origin: 'Team', file: 'broken.md', reason: 'no description' }]
    }
  },
  ai: {
    administration: { href: '#admin', open: noop },
    engines: { rows: [
      { key: 'copilot-cli', used: true, name: 'GitHub Copilot CLI', model: 'gpt-4.1', useText: 'Used', noneHint: false },
      { key: 'none', used: false, name: 'No AI', model: null, useText: 'Use', noneHint: true }
    ] },
    threshold: { value: '0.8', setValue: noop, output: '0.80', invalid: '« high » is not a threshold', preview: noop, disabled: false, refused: 'Out of range' }
  },
  ...overrides
});

const change = (overrides: Partial<Change['pullRequest']> = {}): Change => ({
  chips: { target: 'acme/payments', base: 'main', branch: 'foundry/dictionary-order-status' },
  file: { path: '.foundry/dictionaries/order-status.csv', added: '+1', removed: '−0' },
  diff: { path: '.foundry/dictionaries/order-status.csv', lines: [{ key: '0', kind: 'unchanged', text: '  PENDING' }, { key: '1', kind: 'added', text: '+ SHIPPED' }] },
  pullRequest: {
    title: 'foundry: update dictionary', body: 'Adds SHIPPED.', bodyRows: 3, flags: [],
    target: {
      value: 'github:acme/payments', options: [{ value: 'github:acme/payments', text: 'acme/payments' }, { value: 'azure-devops:contoso/order-api', text: 'contoso/order-api' }],
      choose: noop, base: 'main', setBase: noop, open: noop, openText: 'Open PR on GitHub', disabled: false
    },
    refused: null, opened: null, ...overrides
  }
});

const viewModel = (overrides: Partial<ContextViewModel> = {}): ContextViewModel => ({
  label: key => `[${key}]`,
  algorithms: {
    rows: [
      { key: 'a1', className: 'algorithm', algorithm: 'boundary.values', description: 'Min and max', version: 'v1', checked: true, ariaLabel: 'boundary.values v1 is on', stateClass: 'on', stateText: 'On' },
      { key: 'a2', className: 'algorithm disabled', algorithm: 'contract.numbers', description: '', version: 'v2', checked: false, ariaLabel: 'contract.numbers v2 is off', stateClass: 'off', stateText: 'Off' }
    ],
    warnings: [{ key: 'made.up', text: 'made.up is unknown' }]
  },
  rules: { ruleset: 'Ruleset acme v2', rows: [{ key: 'security.authentication', setting: 'error', rule: 'security.authentication', title: 'Authentication missing · API2:2023', version: 'v3', mark: '✕', levelText: 'Error' }] },
  zones: zones(),
  change: null,
  ...overrides
});

afterEach(cleanup);

describe('ContextView', () => {
  it('writes the header, the algorithms and the rules with the ids and classes of the Svelte screen', () => {
    const { container } = render(<ContextView viewModel={viewModel({ zones: null })} />);
    expect(container.querySelector('section#context.context')?.getAttribute('aria-labelledby')).toBe('context-heading');
    expect(container.querySelector('h2#context-heading')?.textContent).toBe('[ui.context]');
    expect(container.querySelector('#algorithms.card.algorithms h3#algorithms-heading')?.textContent).toBe('[ui.context.algorithms.title]');
    expect([...container.querySelectorAll('#algorithms tbody tr')].map(row => [row.className, row.querySelector('code')?.textContent, row.querySelector('.version')?.textContent])).toEqual([
      ['algorithm', 'boundary.values', 'v1'], ['algorithm disabled', 'contract.numbers', 'v2']]);
    const boxes = [...container.querySelectorAll<HTMLInputElement>('#algorithms td.level input[type="checkbox"]')];
    expect(boxes.map(box => [box.checked, box.disabled, box.getAttribute('aria-label')])).toEqual([[true, true, 'boundary.values v1 is on'], [false, true, 'contract.numbers v2 is off']]);
    expect(container.querySelector('#algorithms .state.on')?.textContent).toBe('On');
    expect(container.querySelector('ul#algorithm-warnings.warnings[role="status"] li.warning')?.textContent).toBe('made.up is unknown');
    expect(container.querySelector('#audit-rules .ruleset')?.textContent).toBe('Ruleset acme v2');
    expect(container.querySelector('#audit-rules tr.rule.error .setting.error')?.textContent).toBe('✕ Error');
    expect(container.querySelector('.columns')).toBeNull();
    expect(container.querySelector('.change')).toBeNull();
  });

  it('writes the empty catalogue as one row, and no warnings list without warnings', () => {
    const { container } = render(<ContextView viewModel={viewModel({ algorithms: { rows: [], warnings: [] }, rules: null })} />);
    expect(container.querySelector('#algorithms td.empty')?.getAttribute('colspan')).toBe('4');
    expect(container.querySelector('#algorithm-warnings')).toBeNull();
    expect(container.querySelector('#audit-rules')).toBeNull();
  });

  it('shows neither the algorithms nor the rules before they are read', () => {
    const { container } = render(<ContextView viewModel={viewModel({ algorithms: null, rules: null, zones: null })} />);
    expect(container.querySelector('#algorithms')).toBeNull();
    expect(container.querySelector('#audit-rules')).toBeNull();
  });

  it('writes the dictionaries, their editor and the flags of a preview made from it', () => {
    const edit = vi.fn();
    const setText = vi.fn();
    const preview = vi.fn();
    const cancel = vi.fn();
    const base = zones();
    const { container } = render(<ContextView viewModel={viewModel({ zones: zones({ dictionaries: {
      rows: base.dictionaries.rows.map(row => ({ ...row, edit })),
      editor: { ...base.dictionaries.editor!, setText, preview, cancel, refused: 'Cannot read it', flags: ['Looks like a credential'] }
    } }) })} />);
    expect([...container.querySelectorAll('#dictionaries tbody tr')].map(row => [row.className, row.querySelector('.name code')?.textContent, row.querySelector('.field code')?.textContent, row.querySelector('.values')?.textContent])).toEqual([
      ['selected', 'order-status.csv', 'order.status', '1 value'], ['', 'currencies.csv', 'payment.currency', '3 values']]);
    const buttons = [...container.querySelectorAll<HTMLButtonElement>('#dictionaries td.edit button')];
    expect(buttons.map(button => [button.getAttribute('aria-label'), button.getAttribute('aria-pressed')])).toEqual([['Edit order-status.csv', 'true'], ['Edit currencies.csv', 'false']]);
    fireEvent.click(buttons[1]!);
    expect(edit).toHaveBeenCalledTimes(1);
    const text = container.querySelector('.editor textarea#dictionary-text') as HTMLTextAreaElement;
    expect(text.value).toBe('PENDING');
    expect(text.rows).toBe(10);
    expect(text.getAttribute('spellcheck')).toBe('false');
    expect(container.querySelector('.editor label[for="dictionary-text"]')?.textContent).toBe('Content of order-status.csv');
    fireEvent.change(text, { target: { value: 'PENDING\nDONE' } });
    expect(setText).toHaveBeenCalledWith('PENDING\nDONE');
    fireEvent.click(container.querySelector('.editor .buttons button.primary') as HTMLElement);
    fireEvent.click(container.querySelectorAll('.editor .buttons button')[1] as HTMLElement);
    expect([preview.mock.calls.length, cancel.mock.calls.length]).toEqual([1, 1]);
    expect(container.querySelector('.editor p.refused[role="alert"]')?.textContent).toBe('Cannot read it');
    expect(container.querySelector('.editor ul.flags[role="status"] li')?.textContent).toBe('Looks like a credential');
  });

  it('writes the memory, the values seen in traffic and their actions', () => {
    const promote = vi.fn();
    const discard = vi.fn();
    const base = zones();
    const { container } = render(<ContextView viewModel={viewModel({ zones: zones({ memory: {
      ...base.memory,
      learned: { ...base.memory.learned!, rows: [{ ...base.memory.learned!.rows[0]!, promote, discard }] },
      traffic: { ...base.memory.traffic!, rows: [{ ...base.memory.traffic!.rows[0]!, promote, discard }] }
    } }) })} />);
    expect(container.querySelector('section#memory .hybrid')?.textContent).toBe('[ui.context.memory.hybrid]');
    expect(container.querySelector('table#memory-values tbody tr .learned code')?.textContent).toBe('CUS-20931');
    expect(container.querySelector('table#memory-values .seen')?.textContent).toBe('3×');
    expect(container.querySelector('p.hint.promoted')?.textContent).toBe('Promoted: customer.yaml');
    expect(container.querySelector('h4#traffic-heading')?.textContent).toBe('[ui.context.traffic]');
    expect(container.querySelector('table#traffic-values tbody tr .dictionary code')?.textContent).toBe('order-status.csv');
    expect(container.querySelector('p.noted[role="status"]')?.textContent).toBe('Discarded CUS-1 of customer.id');
    expect(container.querySelector('#memory > p.refused[role="alert"]')?.textContent).toBe('Cannot discard');
    const actions = [...container.querySelectorAll<HTMLButtonElement>('td.actions button')];
    expect(actions.map(button => button.getAttribute('aria-label'))).toEqual(['Promote CUS-20931', 'Discard CUS-20931', 'Promote SHIPPED', 'Discard SHIPPED']);
    actions.forEach(button => fireEvent.click(button));
    expect([promote.mock.calls.length, discard.mock.calls.length]).toEqual([2, 2]);
  });

  it('says there is nothing to promote, and shows nothing of a list not read yet', () => {
    const base = zones();
    const view = render(<ContextView viewModel={viewModel({ zones: zones({ memory: {
      learned: { rows: [], none: 'none learned', promoted: null }, traffic: { rows: [], none: 'none seen' }, note: null, refused: null
    } }) })} />);
    expect(view.container.querySelector('#memory-values')).toBeNull();
    expect([...view.container.querySelectorAll('#memory .hint')].map(hint => hint.textContent)).toEqual(['[ui.context.memory.intro]', 'none learned', 'none seen']);
    expect(view.container.querySelector('.promoted')).toBeNull();
    view.rerender(<ContextView viewModel={viewModel({ zones: zones({ memory: { ...base.memory, learned: null, traffic: null, note: null, refused: null } }) })} />);
    expect(view.container.querySelector('#memory-values')).toBeNull();
    expect(view.container.querySelector('#traffic-heading')).toBeNull();
  });

  it('writes the skills, where each comes from, the files refused and the warning when the space uses no AI', () => {
    const { container } = render(<ContextView viewModel={viewModel()} />);
    expect(container.querySelector('section#skills .hint strong')?.textContent).toBe('[ui.context.skills.noAi]');
    const rows = [...container.querySelectorAll('table#team-skills tbody tr')];
    expect(rows[0]?.querySelector('.skill-name .kind')?.textContent).toBe('[ui.context.skills.agent]');
    expect(rows[0]?.querySelector('code.commit')?.getAttribute('title')).toBe('a41f9c2e0d');
    expect(rows[0]?.querySelector('code.commit')?.textContent).toBe('at a41f9c2');
    expect(rows[1]?.querySelector('.kind')).toBeNull();
    expect(rows[1]?.querySelector('code.commit')).toBeNull();
    expect(container.querySelector('h4.refused-heading')?.textContent).toBe('[ui.context.skills.refused]');
    expect(container.querySelector('ul#refused-skills li')?.textContent).toBe('Team broken.md no description');
  });

  it('says there are no skills, without the list of files refused', () => {
    const base = zones();
    const { container } = render(<ContextView viewModel={viewModel({ zones: zones({ skills: { noAi: false, list: { rows: [], refused: [] } } }) })} />);
    expect(container.querySelector('#team-skills')).toBeNull();
    expect(container.querySelector('#refused-skills')).toBeNull();
    expect(container.querySelector('#skills strong')).toBeNull();
    expect([...container.querySelectorAll('#skills .hint')].map(hint => hint.textContent)).toContain('[ui.context.skills.none]');
    expect(base.skills.list?.rows).toHaveLength(2);
  });

  it('writes the engines with the one the space uses marked, the Administration link and the threshold slider', () => {
    const open = vi.fn();
    const setValue = vi.fn();
    const preview = vi.fn();
    const base = zones();
    const { container } = render(<ContextView viewModel={viewModel({ zones: zones({ ai: {
      ...base.ai, administration: { href: '#admin', open }, threshold: { ...base.ai.threshold, setValue, preview }
    } }) })} />);
    expect([...container.querySelectorAll('#ai-engines tbody tr')].map(row => [row.className, row.querySelector('td')?.textContent, row.querySelector<HTMLInputElement>('input[type="radio"]')?.checked, row.querySelector('label.use')?.textContent?.trim()])).toEqual([
      ['used', 'GitHub Copilot CLIgpt-4.1', true, 'Used'], ['', 'No AI', false, 'Use']]);
    expect(container.querySelector<HTMLInputElement>('#ai-engines input[type="radio"]')?.disabled).toBe(true);
    expect(container.querySelector('#ai-engines .hint')?.textContent).toBe('[ui.context.ai.noneHint]');
    expect(container.querySelector('#ai-engines code.model')?.textContent).toBe('gpt-4.1');
    const link = container.querySelector('#ai-optional .hint a') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toBe('#admin');
    fireEvent.click(link);
    expect(open).toHaveBeenCalledTimes(1);
    const slider = container.querySelector('section.threshold input#threshold[type="range"]') as HTMLInputElement;
    expect([slider.min, slider.max, slider.step, slider.value]).toEqual(['0', '1', '0.01', '0.8']);
    fireEvent.change(slider, { target: { value: '0.9' } });
    expect(setValue).toHaveBeenCalledWith('0.9');
    expect(container.querySelector('section.threshold output')?.textContent).toBe('0.80');
    expect(container.querySelector('section.threshold .refused')?.textContent).toBe('« high » is not a threshold');
    fireEvent.click(container.querySelector('section.threshold button.primary') as HTMLElement);
    expect(preview).toHaveBeenCalledTimes(1);
  });

  it('shows the engines table only once the engines are read, and no refusal when there is none', () => {
    const base = zones();
    const { container } = render(<ContextView viewModel={viewModel({ zones: zones({ ai: {
      ...base.ai, engines: null, threshold: { ...base.ai.threshold, invalid: null, refused: null }
    } }) })} />);
    expect(container.querySelector('#ai-engines')).toBeNull();
    expect(container.querySelector('section.threshold .refused')).toBeNull();
  });

  it('writes the pull request a change would open: chips, file, diff, title, body and the opening', () => {
    const open = vi.fn();
    const choose = vi.fn();
    const setBase = vi.fn();
    const target = change().pullRequest.target!;
    const { container } = render(<ContextView viewModel={viewModel({ change: change({ target: { ...target, open, choose, setBase } }) })} />);
    expect(container.querySelector('section.change h3#change-heading')?.textContent).toBe('[ui.context.preview]');
    expect([...container.querySelectorAll('.chips .chip')].map(chip => chip.textContent)).toEqual([
      '[ui.context.target] acme/payments', '[ui.context.base] main', '[ui.context.branch] foundry/dictionary-order-status']);
    expect(container.querySelector('#change-files-heading')?.textContent).toBe('[ui.preview.files]');
    expect(container.querySelector('.file .added-count')?.textContent).toBe('+1');
    expect(container.querySelector('.file .removed-count')?.textContent).toBe('−0');
    expect([...container.querySelectorAll('pre#change-diff div')].map(line => [line.className, line.textContent])).toEqual([['unchanged', '  PENDING'], ['added', '+ SHIPPED']]);
    expect((container.querySelector('input#change-title') as HTMLInputElement).readOnly).toBe(true);
    expect((container.querySelector('textarea#change-body') as HTMLTextAreaElement).rows).toBe(3);
    expect((container.querySelector('textarea#change-body') as HTMLTextAreaElement).value).toBe('Adds SHIPPED.');
    expect(container.querySelector('#change-flags')).toBeNull();
    fireEvent.change(container.querySelector('#change-target') as HTMLElement, { target: { value: 'azure-devops:contoso/order-api' } });
    fireEvent.change(container.querySelector('#change-base') as HTMLElement, { target: { value: 'develop' } });
    fireEvent.click(container.querySelector('.target button.primary') as HTMLElement);
    expect([choose.mock.calls, setBase.mock.calls, open.mock.calls.length]).toEqual([[['azure-devops:contoso/order-api']], [['develop']], 1]);
  });

  it('shows the flags of the change, the refusal and the link of the pull request opened', () => {
    const target = change().pullRequest.target!;
    const { container } = render(<ContextView viewModel={viewModel({ change: change({
      flags: ['Looks like a credential'], bodyRows: 6, refused: 'Forge refused', opened: { address: 'https://github.com/acme/payments/pull/9' }, target: { ...target, disabled: true }
    }) })} />);
    expect(container.querySelector('ul#change-flags.flags li')?.textContent).toBe('Looks like a credential');
    expect((container.querySelector('textarea#change-body') as HTMLTextAreaElement).rows).toBe(6);
    expect(container.querySelector('.pull-request p.refused[role="alert"]')?.textContent).toBe('Forge refused');
    const link = container.querySelector('p.opened[role="status"] a') as HTMLAnchorElement;
    expect(link.getAttribute('href')).toBe('https://github.com/acme/payments/pull/9');
    expect(link.getAttribute('rel')).toBe('noopener');
    expect((container.querySelector('.target button.primary') as HTMLButtonElement).disabled).toBe(true);
  });

  it('says that no repository is allowed, instead of the opening, and shows no target chip', () => {
    const { container } = render(<ContextView viewModel={viewModel({ change: { ...change({ target: null }), chips: { target: null, base: 'main', branch: 'b' } } })} />);
    expect(container.querySelector('.target')).toBeNull();
    expect(container.querySelector('.pull-request p.hint')?.textContent).toBe('[ui.context.noRepository]');
    expect(container.querySelectorAll('.chips .chip')).toHaveLength(2);
  });
});
