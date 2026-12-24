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

  it('goes back to the empty text when nothing is chosen, and keeps a text the page imposes', () => {
    const { container, rerender } = setup();
    const name = container.querySelector('#n')!;
    fireEvent.change(container.querySelector('#f')!, { target: { files: [new File(['a'], 'one.yaml')] } });
    fireEvent.change(container.querySelector('#f')!, { target: { files: [] } });
    expect(name.textContent).toBe('none');
    expect(name.getAttribute('title')).toBeNull();
    rerender(<FilePicker id="f" accept=".yaml" nameId="n" shown="forced.har" chooseText="Choose" noneText="none" onChoose={vi.fn()} />);
    expect(name.textContent).toBe('forced.har');
    expect(name.getAttribute('title')).toBe('forced.har');
  });

  it('disables the input and dims its button', () => {
    const { container } = render(<FilePicker id="f" accept=".yaml" disabled chooseText="Choose" noneText="none" onChoose={vi.fn()} />);
    expect(container.querySelector<HTMLInputElement>('#f')!.disabled).toBe(true);
    expect(container.querySelector('label.file-picker-button')!.getAttribute('aria-disabled')).toBe('true');
  });

  it('gives its input to the page, with what describes it and whether its file was refused', () => {
    const node = vi.fn();
    const props = { id: 'f', accept: '.json', chooseText: 'Choose', noneText: 'none', onChoose: vi.fn(), node };
    const { container, rerender } = render(<FilePicker {...props} describedBy="why" invalid />);
    const input = container.querySelector('#f')!;
    expect([node.mock.calls[0]![0], input.getAttribute('aria-describedby'), input.getAttribute('aria-invalid')]).toEqual([input, 'why', 'true']);
    rerender(<FilePicker {...props} invalid={false} />);
    expect([input.getAttribute('aria-describedby'), input.getAttribute('aria-invalid')]).toEqual([null, null]);
  });
});
