// « Quality »: everything there is to do on the contracts of the team, the findings of the audit and the divergences of the
// traffic in one list, and beside it what the traffic covers. The two parts are read apart: one that fails leaves the other
// shown. A divergence is decided where it always was, in its detail, which comes back to its line.
import { useEffect, useEffectEvent, useMemo, useState } from 'react';
import { AuditScreen, type AuditScreenProps } from '../../audit/ui/AuditScreen';
import { AuditCorrectionScreen, type AuditCorrectionScreenProps } from '../../correction/ui/AuditCorrectionScreen';
import { TrafficCoverageScreen, type TrafficCoverageScreenProps } from '../../divergences/ui/TrafficCoverageScreen';
import type { Divergences } from '../../divergences/ui/useDivergences';
import { labelOf } from '../../shared/kernel/labels';
import { DivergenceExamination, type DivergenceExaminationProps } from '../DivergenceExamination/DivergenceExamination';
import { QualityFrame, type QualityTab } from '../QualityFrame/QualityFrame';
import { trafficFindings, trafficNotices } from './trafficFindings';

export type QualityScreenProps = Pick<AuditScreenProps, 'labels' | 'opening' | 'onAudited' | 'onRefusal'> & {
  api: AuditScreenProps['api'] & AuditCorrectionScreenProps['api'] & DivergenceExaminationProps['api'] & TrafficCoverageScreenProps['api'];
  saveFile: AuditCorrectionScreenProps['saveFile'];
  // Read by the app, which counts them beside the entry of the screen.
  divergences: Divergences;
};

export const QualityScreen = ({ api, labels, opening, saveFile, divergences, onAudited, onRefusal }: QualityScreenProps) => {
  const [tab, setTab] = useState<QualityTab>('findings');
  const label = (key: string, ...parameters: unknown[]) => labelOf(labels, key, ...parameters);
  // The traffic goes on while the person works elsewhere: it is compared again each time the screen opens.
  const compareAgain = useEffectEvent(() => divergences.reread());
  useEffect(() => compareAgain(), []);
  const { list, followUps } = divergences;
  const others = useMemo(() => [trafficFindings((key, ...parameters) => labelOf(labels, key, ...parameters), { list, followUps })], [labels, list, followUps]);

  return (
    <AuditScreen api={api} labels={labels} opening={opening} others={others} notices={trafficNotices(label, divergences)}
      onAudited={onAudited} onRefusal={onRefusal}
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
