// The tabs of a screen, moved through with the keyboard as the tabs pattern of WAI-ARIA asks: the arrows go from tab to tab,
// Home and End to the first and the last. The tabs are named « <id>-tab-<key> » and their panels « <id>-panel-<key> ».
import { useRef, type KeyboardEvent } from 'react';

export type TabListProps<Key extends string> = {
  id: string;
  label: string;
  tabs: { key: Key; label: string }[];
  chosen: Key;
  onChoose: (key: Key) => void;
};

export const TabList = <Key extends string>({ id, label, tabs, chosen, onChoose }: TabListProps<Key>) => {
  const buttons = useRef<Partial<Record<Key, HTMLButtonElement | null>>>({});
  const onTabKey = (event: KeyboardEvent<HTMLButtonElement>, from: Key) => {
    const keys = tabs.map(tab => tab.key);
    const at = keys.indexOf(from);
    const moves: Record<string, number> = { ArrowRight: at + 1, ArrowLeft: at - 1 + keys.length, Home: 0, End: keys.length - 1 };
    const to = moves[event.key];
    if (to === undefined) {
      return;
    }
    event.preventDefault();
    const next = keys[to % keys.length] ?? from;
    onChoose(next);
    buttons.current[next]?.focus();
  };
  return (
    <div id={`${id}-tabs`} className="tabs" role="tablist" aria-label={label}>
      {tabs.map(tab => (
        <button key={tab.key} type="button" role="tab" id={`${id}-tab-${tab.key}`} aria-controls={tab.key === chosen ? `${id}-panel-${tab.key}` : undefined}
          aria-selected={tab.key === chosen} tabIndex={tab.key === chosen ? 0 : -1}
          ref={element => { buttons.current[tab.key] = element; }} onClick={() => onChoose(tab.key)} onKeyDown={event => onTabKey(event, tab.key)}>
          {tab.label}
        </button>
      ))}
    </div>
  );
};
