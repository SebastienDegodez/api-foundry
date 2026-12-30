import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { useState } from 'react';
import { afterEach, describe, expect, it } from 'vitest';
import { TabList } from './TabList';

const tabs = [{ key: 'a', label: 'Findings' }, { key: 'b', label: 'Coverage' }, { key: 'c', label: 'History' }];

const Tabs = () => {
  const [chosen, setChosen] = useState('a');
  return <><TabList id="quality" label="Parts" tabs={tabs} chosen={chosen} onChoose={setChosen} /><div role="tabpanel" id={`quality-panel-${chosen}`} aria-labelledby={`quality-tab-${chosen}`} /></>;
};

const chosen = () => screen.getByRole('tab', { selected: true });

afterEach(cleanup);

describe('TabList', () => {
  it('names the panel of the tab chosen, the only one the Tab key reaches', () => {
    render(<Tabs />);
    expect(screen.getByRole('tablist', { name: 'Parts' })).toBeTruthy();
    expect(screen.getAllByRole('tab').map(tab => tab.tabIndex)).toEqual([0, -1, -1]);
    fireEvent.click(screen.getByRole('tab', { name: 'Coverage' }));
    expect(screen.getByRole('tabpanel', { name: 'Coverage' }).id).toBe(chosen().getAttribute('aria-controls'));
  });

  it('moves with the arrows, around both ends, and with Home and End, the focus with the tab', () => {
    render(<Tabs />);
    for (const [key, name] of [['ArrowRight', 'Coverage'], ['End', 'History'], ['ArrowRight', 'Findings'], ['ArrowLeft', 'History'], ['Home', 'Findings'], ['x', 'Findings']] as const) {
      fireEvent.keyDown(chosen(), { key });
      expect(chosen().textContent).toBe(name);
      expect(key === 'x' || document.activeElement === chosen()).toBe(true);
    }
  });
});
