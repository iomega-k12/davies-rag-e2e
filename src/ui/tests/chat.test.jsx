import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import Chat from '../src/screens/Chat.jsx';
import { doneEvent, event, json, replaceApi, streamOf, user } from './fakeApi.js';

const open = (replies) => {
  const calls = replaceApi({ 'GET /chats': () => json([]), ...replies });
  render(<Chat user={user} theme={{ isDark: false, toggle: vi.fn() }} onSwitchUser={vi.fn()} />);
  return calls;
};
const send = (text) => userEvent.type(screen.getByRole('textbox'), `${text}{Enter}`);

describe('Chat', () => {
  it('shows the answer with its steps, and adds the chat to the list', async () => {
    open({
      'POST /stream': () => streamOf(
        event('step', { name: 'Guard', status: 'running', detail: 'Reading your question', seconds: null }),
        event('step', { name: 'Guard', status: 'done', detail: 'ok', seconds: 0.4 }),
        event('text', { text: 'You pay ' }), event('text', { text: '$2,500.' }), doneEvent()),
    });
    await send('Hail?');
    expect(await screen.findByText('You pay $2,500.')).toBeTruthy();
    expect((await screen.findByText(/1 step/)).closest('details').open).toBe(true);
    expect(await screen.findByRole('button', { name: /^Hail/ })).toBeTruthy();
  });

  it.each([['on', true], ['off', false]])('shows the plan before the answer when streaming is %s', async (_, isStreaming) => {
    let reply;
    open({ 'POST /stream': () => new Response(new ReadableStream({ start(controller) { reply = (text) => controller.enqueue(new TextEncoder().encode(text)); } })) });
    if (!isStreaming) await userEvent.click(screen.getByRole('switch', { name: 'Stream answers' }));
    await send('Hail?');

    reply(event('step', { name: 'Plan', status: 'done', detail: 'us_policy; only home', seconds: 1.2 }));
    expect(await screen.findByText('US policies; only home')).toBeTruthy();
    expect(screen.queryByText('The assistant said:')).toBeNull();

    // Without streaming, a first piece must not show up yet.
    reply(event('text', { text: 'You pay ' }));
    if (isStreaming) await screen.findByText('You pay');
    else {
      await new Promise((resolve) => { setTimeout(resolve, 100); });
      expect(screen.queryByText('You pay')).toBeNull();
    }
    reply(event('text', { text: '$2,500.' }) + doneEvent());
    const answer = await screen.findByText('You pay $2,500.');
    const plan = screen.getByText('US policies; only home');
    expect(plan.compareDocumentPosition(answer) & Node.DOCUMENT_POSITION_FOLLOWING).toBeTruthy();
  });

  it('keeps the question after an error, and Retry sends it again', async () => {
    const calls = open({ 'POST /stream': [undefined, () => streamOf(event('text', { text: 'Now it works.' }), doneEvent())] });
    await send('Hail?');
    const alert = await screen.findByRole('alert');
    expect(alert.textContent).toContain('Cannot reach the server');
    expect(screen.getByText('Hail?')).toBeTruthy();

    await userEvent.click(within(alert).getByRole('button', { name: 'Retry' }));
    expect(await screen.findByText('Now it works.')).toBeTruthy();
    expect(screen.queryByRole('alert')).toBeNull();
    expect(calls.filter((call) => call.url.endsWith('/stream')).map((call) => call.body.text)).toEqual(['Hail?', 'Hail?']);
  });

  it('opens an old chat with its sources and cards', async () => {
    const details = {
      status: 'answered', fromCache: true, steps: [], cards: [{ kind: 'time', city: 'Pune', localTime: '2026-12-29T19:05:00+05:30' }],
      sources: [{ number: 1, kind: 'tool', title: 'Local time', page: null, section: 'Pune', url: null, text: 'x', sql: null }],
    };
    open({
      'GET /chats': () => json([{ chatId: 'c1', title: 'Time in Pune', updatedAt: '2026-01-05T10:00:00Z' }]),
      'GET /chats/c1': () => json({ chatId: 'c1', title: 'Time in Pune', updatedAt: '2026-01-05T10:00:00Z', messages: [
        { role: 'user', text: 'What time is it?', createdAt: '2026-01-05T10:00:00Z', details: null },
        { role: 'assistant', text: 'It is evening.', createdAt: '2026-01-05T10:00:00Z', details },
      ] }),
    });
    await userEvent.click(await screen.findByRole('button', { name: /Time in Pune/ }));
    expect(await screen.findByText('7:05 PM IST')).toBeTruthy();
    expect(screen.getByText('From cache')).toBeTruthy();
    expect(screen.getByRole('region', { name: 'Sources' })).toBeTruthy();
  });

  it('shows what is wrong with a preference, and keeps the panel open', async () => {
    open({
      'GET /preferences': () => json({ displayName: 'Maria', temperatureUnit: 'F' }),
      'PUT /preferences': () => json({ title: "Some preferences can't be saved.", errors: { food: ['Use at most 100 characters.'] } }, 400),
    });
    await userEvent.click(screen.getByRole('button', { name: 'Open preferences' }));
    expect((await screen.findByLabelText('Fahrenheit (°F)')).checked).toBe(true);
    await userEvent.click(screen.getByRole('button', { name: 'Save preferences' }));
    expect(await screen.findByText('Use at most 100 characters.')).toBeTruthy();
  });
});
