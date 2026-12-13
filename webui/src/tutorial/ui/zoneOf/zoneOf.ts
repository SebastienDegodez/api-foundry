// What a step shows, from the id of its element: the block the page leaves sharp around it, and the element framed in
// that block. A heading stands for the region it names (the section that cites it in aria-labelledby, else the section
// around it), which is both the block and what is framed; a control or a list is framed inside the card or section
// that holds it, so the person reads its context while picking in it, or in the largest of its containers that fits
// the limit when that card is too tall.
export type Zone = { block: HTMLElement; element: HTMLElement };

const BLOCKS = 'section, article';

// The largest container of the element, up to the card or section that holds it, still no taller than the limit: a
// block as tall as the screen would leave nothing blurred and nothing to look at.
function blockAround(element: HTMLElement, limit: number): HTMLElement {
  const holder = element.parentElement?.closest<HTMLElement>(BLOCKS);
  if (!holder) {
    return element;
  }
  let block = element;
  for (let parent = element.parentElement; parent; parent = parent.parentElement) {
    if (parent.getBoundingClientRect().height > limit) {
      break;
    }
    block = parent;
    if (parent === holder) {
      break;
    }
  }
  return block;
}

export function zoneOf(root: Document | ShadowRoot, id: string, limit = Number.POSITIVE_INFINITY): Zone | null {
  const element = root.querySelector<HTMLElement>(`#${CSS.escape(id)}`);
  if (!element) {
    return null;
  }
  if (/^H[1-6]$/.test(element.tagName)) {
    const region = root.querySelector<HTMLElement>(`[aria-labelledby~="${CSS.escape(id)}"]`)
      ?? element.closest<HTMLElement>(`${BLOCKS}, fieldset`)
      ?? element;
    return { block: region, element: region };
  }
  return { block: blockAround(element, limit), element };
}
