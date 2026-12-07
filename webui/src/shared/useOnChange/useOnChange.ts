import { useState } from 'react';

// Calls `changed` in the render where one of `values` differs from the previous render, so that the state it resets is
// never shown with the new values, not even for one frame (React: « Adjusting some state when a prop changes »).
// `changed` may set only the state of the component that calls this hook, and never writes a ref.
export const useOnChange = (values: readonly unknown[], changed: () => void) => {
  const [seen, setSeen] = useState(values);
  if (values.length !== seen.length || values.some((value, index) => !Object.is(value, seen[index]))) {
    setSeen(values);
    changed();
  }
};
