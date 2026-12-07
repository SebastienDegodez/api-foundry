import type { ReactNode } from 'react';
import { createRoot } from 'react-dom/client';

type Steps = {
  // Renders `element`, then waits until every effect and every answer settled meanwhile has run.
  render: (element: ReactNode) => Promise<void>;
  // Runs what a person does, then waits the same way.
  run: (step: () => void) => Promise<void>;
};

const settled = () => new Promise(resolve => setTimeout(resolve, 20));

// Renders as a browser does, outside act: the passive effects of a commit run in a later task, so an answer settled
// during the commit (in a layout effect) arrives before them.
export async function withoutAct(steps: (each: Steps) => Promise<void>) {
  const flag = globalThis as { IS_REACT_ACT_ENVIRONMENT?: boolean };
  const before = flag.IS_REACT_ACT_ENVIRONMENT;
  flag.IS_REACT_ACT_ENVIRONMENT = false;
  const root = createRoot(document.createElement('div'));
  try {
    await steps({
      render: async element => {
        root.render(element);
        await settled();
      },
      run: async step => {
        step();
        await settled();
      }
    });
  } finally {
    root.unmount();
    flag.IS_REACT_ACT_ENVIRONMENT = before;
  }
}
