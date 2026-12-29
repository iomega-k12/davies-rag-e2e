import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import AssistantMessage from '../src/components/AssistantMessage.jsx';
import { newReply } from '../src/state/reply.js';

const source = (number, others) => ({ number, kind: 'document', title: `Policy ${number}`, page: 9, section: '4.3 Hail', url: null, text: `Text ${number}`, sql: null, ...others });
const show = (others) => render(
  <AssistantMessage reply={{ ...newReply('r1', 'Hail?'), state: 'done', status: 'answered', ...others }} isBusy={false} onSend={vi.fn()} onRetry={vi.fn()} />,
);

describe('an answer', () => {
  it('shows HTML as text and never runs it', () => {
    const { container } = show({ text: 'Hi <script>alert(1)</script><img src=x onerror=alert(1)> ![x](https://example.com/x.png)' });
    expect(container.querySelector('script, img')).toBeNull();
    expect(container.textContent).toContain('<script>');
  });

  it('opens only websites', () => {
    show({ text: '[good](https://example.com) [bad](javascript:alert(1))' });
    expect(screen.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual(['https://example.com']);
  });

  it('leads from number 2 to source 2', async () => {
    show({ text: 'You pay $2,500 [2].', sources: [source(1), source(2)] });
    await userEvent.click(screen.getByRole('button', { name: 'Show source 2' }));
    expect(document.activeElement.textContent).toContain('Policy 2');
    expect(document.activeElement.parentElement.open).toBe(true);
  });

  it('makes no link for a number without a source', () => {
    show({ text: 'See [7].', sources: [source(1)] });
    expect(screen.queryByRole('button', { name: 'Show source 7' })).toBeNull();
    expect(screen.getByText('See [7].')).toBeTruthy();
  });

  it('marks an online source', () => {
    show({ text: 'x [1]', sources: [source(1, { kind: 'web', page: null, section: 'example.com, Dec 1, 2026', url: 'https://example.com' })] });
    expect(screen.getByText('Online')).toBeTruthy();
  });

  it('shows a declined answer quietly, with the closest sources', () => {
    show({ status: 'declined', text: 'I found nothing.', sources: [source(1)] });
    expect(screen.queryByRole('alert')).toBeNull();
    expect(screen.getByRole('region', { name: 'Closest sources' })).toBeTruthy();
  });
});

describe('cards', () => {
  const customers = { kind: 'records', source: 1, columns: ['CustomerNumber', 'FullName', 'City'], rows: [['CUS-1001', 'Asha Verma', 'Leeds'], ['CUS-1004', 'Tomasz Nowak', 'Leeds']], isCut: false };

  it('asks for the details of the customer that was clicked', async () => {
    const onSend = vi.fn();
    render(<AssistantMessage reply={{ ...newReply('r1', ''), state: 'done', status: 'answered', text: 'Two', cards: [customers] }} isBusy={false} onSend={onSend} />);
    await userEvent.click(screen.getByRole('button', { name: /Asha Verma/ }));
    expect(onSend.mock.calls[0][0]).toContain('CUS-1001');
  });

  it('shows the amounts of a claim in pounds', () => {
    show({ text: 'One', cards: [{ kind: 'records', source: 1, columns: ['ClaimNumber', 'Status', 'ClaimedAmount', 'PaidAmount'], rows: [['CLM-1001', 'In review', '4200', '(none)']], isCut: false }] });
    expect(screen.getByText('£4,200')).toBeTruthy();
    expect(screen.getByText('Looked up claims')).toBeTruthy();
  });

  it('shows the time of the city and the credit of the weather', () => {
    show({ text: 'Clear', cards: [{ kind: 'weather', city: 'Pune', temperature: 67, unit: 'F', condition: 'clear sky', humidity: 82, localTime: '2026-12-29T07:41:23.4+05:30' }] });
    expect(screen.getByText(/Local time 7:41 AM IST/)).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Weather data by Open-Meteo' })).toBeTruthy();
  });
});
