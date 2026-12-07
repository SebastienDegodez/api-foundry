import { SetupStep } from '../SetupStep/SetupStep';
import type { OnboardingViewModel } from '../useOnboardingViewModel';
import { CellText } from './CellText/CellText';

type CompareTableProps = Pick<OnboardingViewModel, 'label' | 'capabilities'>;

// What changes with and without Microcks.
export const CompareTable = ({ label, capabilities }: CompareTableProps) => (
  <SetupStep titleId="step-compare" wide>
    <h3 id="step-compare">{label('ui.setup.compare')}</h3>
    <table>
      <thead>
        <tr>
          <th scope="col">{label('ui.setup.compare.capability')}</th>
          <th scope="col">{label('ui.setup.compare.without')}</th>
          <th scope="col">{label('ui.setup.compare.with')}</th>
        </tr>
      </thead>
      <tbody>
        {capabilities.map(capability => (
          <tr key={capability.key}>
            <td>{capability.name}</td>
            <td className={capability.muted ? 'muted' : undefined}><CellText parts={capability.without} /></td>
            <td><CellText parts={capability.with} /></td>
          </tr>
        ))}
      </tbody>
    </table>
  </SetupStep>
);
