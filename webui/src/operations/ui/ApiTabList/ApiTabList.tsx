// The tabs of the page of an API (EP-001-S24), moved through with the keyboard as the tabs pattern of WAI-ARIA asks.
import { useRef, type KeyboardEvent } from 'react';
import type { ApiTab, OperationPageViewModel } from '../useOperationPageViewModel/useOperationPageViewModel';

export const ApiTabList = ({ vm }: { vm: OperationPageViewModel }) => {
  const tabs = useRef<Record<string, HTMLButtonElement | null>>({});
  // The arrows move from tab to tab, Home and End to the first and the last.
  const onTabKey = (event: KeyboardEvent<HTMLButtonElement>, from: ApiTab) => {
    const keys = vm.tabs.map(tab => tab.key);
    const at = keys.indexOf(from);
    const moves: Record<string, number> = { ArrowRight: at + 1, ArrowLeft: at - 1 + keys.length, Home: 0, End: keys.length - 1 };
    const to = moves[event.key];
    if (to === undefined) {
      return;
    }
    event.preventDefault();
    const next = keys[to % keys.length] ?? from;
    vm.chooseTab(next);
    tabs.current[next]?.focus();
  };
  return (
    <div id="api-tabs" className="tabs" role="tablist" aria-label={vm.label('ui.api.tabs', vm.name)}>
      {vm.tabs.map(tab => (
        <button key={tab.key} type="button" role="tab" id={`api-tab-${tab.key}`} aria-controls={`api-panel-${tab.key}`}
          aria-selected={tab.key === vm.tab} tabIndex={tab.key === vm.tab ? 0 : -1}
          ref={element => { tabs.current[tab.key] = element; }} onClick={() => vm.chooseTab(tab.key)} onKeyDown={event => onTabKey(event, tab.key)}>
          {tab.label}
        </button>
      ))}
    </div>
  );
};
