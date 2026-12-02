// The labels of the page come from the message file of the person's language
// (/api/messages, E1.21); their parameters are written {0}, {1}…
export function labelOf(labels, key, ...parameters) {
  const pattern = labels[key] ?? key;
  return pattern.replace(/\{(\d+)\}/g, (placeholder, index) => String(parameters[Number(index)] ?? ''));
}

// A technique as the person reads it, never its code (« Boundary values », not
// « boundary-values »); an unknown code is shown as it is.
export function techniqueLabel(labels, technique) {
  const key = `ui.technique.${technique}`;
  return labels[key] ?? technique;
}

// The technique a person reads, then its versioned algorithm when it has one.
export function citation(labels, entry) {
  const technique = techniqueLabel(labels, entry.technique);
  return entry.algorithm ? `${technique}, ${entry.algorithm}` : technique;
}
