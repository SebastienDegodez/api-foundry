import type { ReactNode } from 'react';
import { TabList } from '../../shared/TabList/TabList';
import type { Label } from '../../shared/kernel/labels';

export type QualityTab = 'findings' | 'coverage';

export type QualityFrameProps = { label: Label; tab: QualityTab; onTab: (tab: QualityTab) => void; children: ReactNode };

// The title of « Quality », its tabs, and the panel of the one chosen.
export const QualityFrame = ({ label, tab, onTab, children }: QualityFrameProps) => (
  <div className="quality-frame">
    <h2>{label('ui.tab.audit')}</h2>
    <TabList id="quality" label={label('ui.quality.tabs')} chosen={tab} onChoose={onTab}
      tabs={[{ key: 'findings', label: label('ui.quality.tab.findings') }, { key: 'coverage', label: label('ui.quality.tab.coverage') }]} />
    <div role="tabpanel" id={`quality-panel-${tab}`} aria-labelledby={`quality-tab-${tab}`}>{children}</div>
  </div>
);
