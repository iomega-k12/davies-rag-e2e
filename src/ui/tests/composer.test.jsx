import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import Composer from '../src/components/Composer.jsx';

const show = (isReplying = false) => {
  const onSend = vi.fn();
  render(<Composer examples={['Weather in Pune?']} isReplying={isReplying} onSend={onSend} />);
  return { onSend, box: screen.getByRole('textbox') };
};

describe('Composer', () => {
  it('sends with Enter and clears the box', async () => {
    const { onSend, box } = show();
    await userEvent.type(box, ' Hail? {Enter}');
    expect(onSend).toHaveBeenCalledExactlyOnceWith('Hail?');
    expect(box.value).toBe('');
  });

  it('starts a new line with Shift+Enter', async () => {
    const { onSend, box } = show();
    await userEvent.type(box, 'a{Shift>}{Enter}{/Shift}b');
    expect(box.value).toBe('a\nb');
    expect(onSend).not.toHaveBeenCalled();
  });

  it('sends nothing while the assistant replies, but keeps the text', async () => {
    const { onSend, box } = show(true);
    await userEvent.type(box, 'Hail?{Enter}');
    expect(onSend).not.toHaveBeenCalled();
    expect(box.value).toBe('Hail?');
    expect(screen.getByRole('button', { name: 'Send message' }).disabled).toBe(true);
  });
});
