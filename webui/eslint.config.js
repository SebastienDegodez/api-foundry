import cleanArchitecture from './eslint/clean-architecture.js';
import * as typescriptParser from './eslint/typescript-parser.js';

const typescript = (files, plugins) => ({
  name: `webui/parser ${files}`,
  files: [files],
  languageOptions: {
    parser: typescriptParser,
    parserOptions: {
      requireConfigFile: false,
      babelOptions: { babelrc: false, configFile: false, parserOpts: { plugins } }
    }
  }
});

// The two entry points of the build (the custom element, the standalone page) and the test doubles every feature's tests
// share belong to no layer.
const entrypoints = ['element/**', 'shell/**', 'testing/**'];

// A test sits beside the file it tests (ApiChip/ApiChip.test.tsx): the folder rule, which reads ApiChip.test as the name
// of a component, does not apply to it.
const testsBesideTheirFile = {
  name: 'webui/tests beside their file',
  files: ['src/**/*.test.{ts,tsx}'],
  rules: { 'clean-architecture/component-folder': 'off' }
};

// The shared kernel (Evans): the data of Foundry's HTTP resources and the labels of the page, which every layer of every
// feature reads. It imports only itself and, like application/, runs without React and without the network.
const kernel = 'src/shared/kernel';
const kernelElement = { element: { type: 'kernel' } };
const reachingTheKernel = (policy) => ({ ...policy, allow: { to: [policy.allow.to, kernelElement].flat() } });
const withSharedKernel = (configs) => configs.flatMap((config) => {
  if (config.name === 'clean-architecture/layers') {
    const [severity, options] = config.rules['boundaries/dependencies'];
    return [{
      ...config,
      settings: {
        ...config.settings,
        'boundaries/elements': [{ type: 'kernel', pattern: kernel, partialMatch: false }, ...config.settings['boundaries/elements']]
      },
      rules: {
        ...config.rules,
        'boundaries/dependencies': [severity, {
          ...options,
          policies: [...options.policies.map(reachingTheKernel), { from: kernelElement, allow: { to: kernelElement } }]
        }]
      }
    }];
  }
  if (config.name === 'clean-architecture/application-knows-no-framework') {
    return [config, { ...config, name: 'webui/kernel knows no framework', files: [`${kernel}/**/*.ts`] }];
  }
  return [config];
});

// The rules still broken where the guard arrived: a warning in the files listed, an error everywhere else. A file leaves
// its list when it is fixed.
const notYet = (rule, files) => ({ name: `webui/not yet ${rule}`, files, rules: { [rule]: 'warn' } });

export default [
  typescript('src/**/*.ts', ['typescript']),
  typescript('src/**/*.tsx', ['typescript', 'jsx']),
  ...withSharedKernel(cleanArchitecture({ root: 'src', entrypoints: ['main.tsx', 'main.ts', 'vite-env.d.ts', ...entrypoints] })),
  // Screens, Views, ViewModels and the app's hooks still sit flat in their folder.
  notYet('clean-architecture/component-folder', ['src/*/ui/*.{ts,tsx}', 'src/app/*.ts']),
  // These use cases still read the types of FoundryApi, the labels or the diff helpers from shared/application.
  notYet('boundaries/dependencies', [
    'src/admin/application/admin.test.ts',
    'src/admin/application/admin.ts',
    'src/divergences/application/divergences.test.ts',
    'src/divergences/application/divergences.ts',
    'src/generate/application/contractSummary.test.ts',
    'src/generate/application/contractSummary.ts',
    'src/generate/application/generationNeeds.test.ts',
    'src/generate/application/generationNeeds.ts',
    'src/generate/application/trafficContract.test.ts',
    'src/generate/application/trafficContract.ts',
    'src/onboarding/application/setup.ts',
    'src/overview/application/coverage.ts',
    'src/preview/application/preview.test.ts',
    'src/preview/application/preview.ts',
    'src/review/application/editor.ts',
    'src/settings/application/settings.ts',
    'src/sources/application/patterns.test.ts',
    'src/sources/application/patterns.ts',
    'src/sources/application/sources.test.ts',
    'src/sources/application/sources.ts',
    'src/workflows/application/workflows.test.ts',
    'src/workflows/application/workflows.ts'
  ]),
  notYet('no-nested-ternary', [
    'src/app/App/App.tsx',
    'src/divergences/ui/DivergencesView.tsx',
    'src/divergences/ui/FieldDivergences/FieldDivergences.tsx',
    'src/divergences/ui/UnmatchedTraffic/UnmatchedTraffic.tsx',
    'src/divergences/ui/useContractCoverageViewModel.ts',
    'src/generate/ui/useGenerateViewModel.ts',
    'src/navigation/ui/Connections/Connections.tsx',
    'src/preview/ui/usePreviewViewModel.ts',
    'src/review/ui/ExampleRow/ExampleRow.tsx',
    'src/review/ui/useReviewViewModel.ts',
    'src/shared/application/correction.ts',
    'src/workflows/ui/WorkflowOutcome/WorkflowOutcome.tsx'
  ]),
  notYet('react/no-array-index-key', [
    'src/context/ui/ChangePreview/ChangePreview.tsx',
    'src/context/ui/DictionariesCard/DictionaryEditor/DictionaryEditor.tsx',
    'src/correction/ui/ChecksTable/ChecksTable.tsx',
    'src/divergences/ui/ContractCoverageView.tsx',
    'src/generate/ui/GenerationNeeds/GenerationNeeds.tsx',
    'src/generate/ui/ProtocolsTable/ProtocolsTable.tsx',
    'src/generate/ui/TrafficContractPreview/TrafficContractPreview.tsx',
    'src/overview/ui/ContractTrafficZone/ContractTraffic/ContractTraffic.tsx',
    'src/preview/ui/ChecksTable/ChecksTable.tsx',
    'src/review/ui/ExampleRow/Breakable/Breakable.tsx',
    'src/review/ui/Notices/Notices.tsx',
    'src/review/ui/ProposalNotes/ProposalNotes.tsx',
    'src/review/ui/UncoveredDetails/UncoveredDetails.tsx',
    'src/workflows/ui/ContractLinks/ContractLinks.tsx',
    'src/workflows/ui/WorkflowDetail/WorkflowDetail.tsx',
    'src/workflows/ui/WorkflowDocuments/WorkflowDocuments.tsx',
    'src/workflows/ui/WorkflowSteps/WorkflowSteps.tsx'
  ]),
  notYet('react/function-component-definition', [
    'src/divergences/ui/useContractCoverageViewModel.test.tsx',
    'src/sources/ui/usePathPatternsViewModel.test.tsx'
  ]),
  notYet('jsx-a11y/click-events-have-key-events', [
    'src/generate/ui/KindChoice/KindChoice.tsx',
    'src/search/ui/SearchResults/SearchResults.tsx'
  ]),
  notYet('jsx-a11y/no-static-element-interactions', [
    'src/generate/ui/KindChoice/KindChoice.tsx'
  ]),
  notYet('react/jsx-no-leaked-render', [
    'src/overview/ui/ContractTrafficZone/ContractTraffic/ContractTraffic.tsx',
    'src/overview/ui/ContractTrafficZone/ContractTrafficZone.tsx',
    'src/overview/ui/Deliveries/Deliveries.tsx',
    'src/overview/ui/OperationCoverage/OperationCoverage.tsx'
  ]),
  notYet('react/no-multi-comp', [
    'src/sources/ui/usePathPatternsViewModel.test.tsx'
  ]),
  testsBesideTheirFile
];
