import { fireEvent, render } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { FilePicker } from './FilePicker';

const setup = (onChoose = vi.fn()) => render(
  <FilePicker id="f" accept=".yaml" multiple nameId="n" chooseText="Choose" noneText="none" onChoose={onChoose} />,
);

describe('FilePicker', () => {
  it('shows the empty text, then every chosen name, whole in the title', () => {
    const onChoose = vi.fn();
    const { container } = setup(onChoose);
    const name = container.querySelector('#n')!;
    expect(name.textContent).toBe('none');
    const files = [new File(['a'], 'one.yaml'), new File(['b'], 'a-very-long-name-two.yaml')];
    fireEvent.change(container.querySelector('#f')!, { target: { files } });
    expect(name.textContent).toBe('one.yaml, a-very-long-name-two.yaml');
    expect(name.getAttribute('title')).toBe('one.yaml, a-very-long-name-two.yaml');
    expect(onChoose).toHaveBeenCalledWith(files);
  });
});
