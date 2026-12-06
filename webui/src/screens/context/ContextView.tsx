import { AiCard } from './AiCard/AiCard';
import { AlgorithmsCard } from './AlgorithmsCard/AlgorithmsCard';
import { AuditRulesCard } from './AuditRulesCard/AuditRulesCard';
import { ChangePreview } from './ChangePreview/ChangePreview';
import { DictionariesCard } from './DictionariesCard/DictionariesCard';
import { MemoryCard } from './MemoryCard/MemoryCard';
import { SkillsCard } from './SkillsCard/SkillsCard';
import type { ContextViewModel } from './useContextViewModel';

export type ContextViewProps = { viewModel: ContextViewModel };

// The Context screen (PRD §19, Contexte): markup only, everything it shows comes ready from the ViewModel.
export const ContextView = ({ viewModel: vm }: ContextViewProps) => {
  const { label, algorithms, rules, zones, change } = vm;
  return (
    <section id="context" className="context" aria-labelledby="context-heading">
      <div className="zone-header">
        <h2 id="context-heading">{label('ui.context')}</h2>
        <p>{label('ui.context.intro')}</p>
      </div>
      {algorithms ? <AlgorithmsCard label={label} algorithms={algorithms} /> : null}
      {rules ? <AuditRulesCard label={label} rules={rules} /> : null}
      {zones ? (
        <div className="columns">
          <DictionariesCard label={label} dictionaries={zones.dictionaries} />
          <MemoryCard label={label} memory={zones.memory} />
          <SkillsCard label={label} skills={zones.skills} />
          <AiCard label={label} ai={zones.ai} />
        </div>
      ) : null}
      {change ? <ChangePreview label={label} change={change} /> : null}
    </section>
  );
};
