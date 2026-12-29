import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import App from '../src/App.jsx';
import { json, replaceApi, user } from './fakeApi.js';

const signIn = async (text) => {
  render(<App />);
  if (text) await userEvent.type(screen.getByLabelText('Staff User ID'), text);
  await userEvent.click(screen.getByRole('button', { name: 'Continue to chat' }));
};

describe('SignIn', () => {
  it('asks for an ID', async () => {
    await signIn('');
    expect((await screen.findByRole('alert')).textContent).toBe('Please enter a Staff User ID.');
  });

  it('refuses an unknown ID', async () => {
    replaceApi({ 'POST /sign-in': () => json({ title: 'There is no user with this ID.' }, 404) });
    await signIn('nobody');
    expect((await screen.findByRole('alert')).textContent).toBe('There is no user with this ID.');
  });

  it.each([
    ['nothing answers', undefined],
    ['nginx answers for the API', () => new Response('<html>Bad gateway</html>', { status: 502 })],
  ])('says that the server is unreachable if %s', async (_, reply) => {
    replaceApi({ 'POST /sign-in': reply });
    await signIn('maria.lopez');
    expect((await screen.findByRole('alert')).textContent).toContain('Cannot reach the server');
  });

  it('signs in a sample user with one click', async () => {
    const calls = replaceApi({ 'POST /sign-in': () => json({ ...user, preferences: {} }), 'GET /chats': () => json([]) });
    render(<App />);
    await userEvent.click(screen.getByRole('button', { name: /Maria Lopez\s*US/ }));
    expect(await screen.findByText('How can I help today?')).toBeTruthy();
    expect(calls[0].body).toEqual({ userId: 'maria.lopez' });
  });

  it('opens the chat, and stays signed in after a reload', async () => {
    replaceApi({ 'POST /sign-in': () => json({ ...user, preferences: {} }), 'GET /chats': () => json([]) });
    await signIn('maria.lopez');
    expect(await screen.findByText('How can I help today?')).toBeTruthy();
    expect(JSON.parse(sessionStorage.getItem('customer-assistant.user'))).toEqual(user);
  });
});
