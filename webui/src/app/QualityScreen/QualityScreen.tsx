// « Quality »: everything there is to do on the contracts of the team, the findings of the audit, what they lack for an agent
// and the divergences of the traffic in one list, and beside it what the traffic covers. Each part is read apart: one that fails
// leaves the others shown. A divergence is decided where it always was, in its detail, which comes back to its line.
import { useEffect, useEffectEvent, useMemo, useState } from 'react';
import { AuditScreen, type AuditScreenProps } from '../../audit/ui/AuditScreen';
import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';
import { TrafficCoverageScreen, type TrafficCoverageScreenProps } from '../../divergences/ui/TrafficCoverageScreen';
import type { AgentFindings } from '../../contractScore/ui/useAgentFindings/useAgentFindings';
import type { Divergences } from '../../divergences/ui/useDivergences';
import { labelOf } from '../../shared/kernel/labels';
import { DivergenceExamination, type DivergenceExaminationProps } from '../DivergenceExamination/DivergenceExamination';
import { QualityFrame, type QualityTab } from '../QualityFrame/QualityFrame';
import { agentFindings, agentNotices } from './agentFindings';
import { trafficFindings, trafficNotices } from './trafficFindings';

export type QualityScreenProps = Pick<AuditScreenProps, 'labels' | 'opening' | 'openingType' | 'onAudited' | 'onRefusal'> & {
  api: AuditScreenProps['api'] & AuditCorrectionScreenProps['api'] & DivergenceExaminationProps['api'] & TrafficCoverageScreenProps['api'];
  saveFile: AuditCorrectionScreenProps['saveFile'];
  // Read by the app, which counts them beside the entry of the screen.
  divergences: Divergences;
  agents: AgentFindings;
  // Opens the score of an API, on its page; none where that page does not exist (inside Microcks).
  onScore?: ((name: string) => void) | undefined;
};

export const QualityScreen = ({ api, labels, opening, openingType, saveFile, divergences, agents, onScore, onAudited, onRefusal }: QualityScreenProps) => {
  const [tab, setTab] = useState<QualityTab>('findings');
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  // The traffic goes on while the person works elsewhere: it is compared again each time the screen opens.
  const compareAgain = useEffectEvent(() => divergences.reread());
  useEffect(() => compareAgain(), []);
  const { list, followUps } = divergences;
  const others = useMemo(() => {
    const written = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
    return [agentFindings(written, agents.list, onScore), trafficFindings(written, { list, followUps })];
  }, [labels, list, followUps, agents.list, onScore]);
  // The audit was read, or ran: what it now tells is no longer told by the type « Agents ».
  const audited: QualityScreenProps['onAudited'] = overview => {
    agents.reread();
    onAudited(overview);
  };

  return (
    <AuditScreen api={api} labels={labels} opening={opening} openingType={openingType} others={others} notices={[...agentNotices(label, agents), ...trafficNotices(label, divergences)]}
      onAudited={audited} onRefusal={onRefusal}
      renderCorrection={(preview, onBack) => (
        <AuditCorrectionScreen key={preview.contract + preview.digest} api={api} labels={labels} preview={preview} onBack={onBack} saveFile={saveFile} />
      )}
      renderExamination={(finding, onBack) => (
        <DivergenceExamination api={api} labels={labels} saveFile={saveFile} divergences={divergences} divergence={finding} onBack={onBack} onRefusal={onRefusal} />
      )}
      renderFrame={findings => (
        <QualityFrame label={label} tab={tab} onTab={setTab}>
          {tab === 'findings' ? findings : <TrafficCoverageScreen api={api} labels={labels} onRefusal={onRefusal} onCompare={divergences.reread} />}
        </QualityFrame>
      )} />
  );
};
