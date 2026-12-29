import { ApiError } from './ApiError.js';
import { readEvents } from './readEvents.js';
import { request, requestJson } from './request.js';

const pathOf = (userId) => `/users/${encodeURIComponent(userId)}`;

export const signIn = (userId) => requestJson('/sign-in', { method: 'POST', body: { userId } });

export const getPreferences = (userId, signal) => requestJson(`${pathOf(userId)}/preferences`, { signal });

export const savePreferences = (userId, preferences) =>
  requestJson(`${pathOf(userId)}/preferences`, { method: 'PUT', body: preferences });

export const listChats = (userId, signal) => requestJson(`${pathOf(userId)}/chats`, { signal });

export const getChat = (userId, chatId, signal) => requestJson(`${pathOf(userId)}/chats/${chatId}`, { signal });

/** Sends a message and gives the events of the reply. The last one is always "done". */
export async function* sendMessage(userId, chatId, text, signal) {
  const response = await request(`${pathOf(userId)}/chats/${chatId}/messages/stream`, { method: 'POST', body: { text }, signal });
  try {
    for await (const event of readEvents(response)) {
      if (event.name === 'error') throw new ApiError(event.data.message, 502);
      yield event;
      if (event.name === 'done') return;
    }
  } catch (error) {
    if (signal?.aborted || error instanceof ApiError) throw error;
  }
  // The stream broke off or ended too early.
  throw new ApiError('The connection was lost before the answer was complete. Please try again.');
}
