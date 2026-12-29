import { vi } from 'vitest';

export const user = { userId: 'maria.lopez', displayName: 'Maria Lopez', group: 'US business user' };

export const json = (body, status = 200) => new Response(JSON.stringify(body), { status });

/** A response that arrives in exactly these pieces. */
export function streamOf(...pieces) {
  const encoder = new TextEncoder();
  return new Response(new ReadableStream({
    start(controller) {
      for (const piece of pieces) controller.enqueue(typeof piece === 'string' ? encoder.encode(piece) : piece);
      controller.close();
    },
  }));
}

export const event = (name, data) => `event: ${name}\ndata: ${JSON.stringify(data)}\n\n`;

export const doneEvent = (status = 'answered') =>
  event('done', { chat: { chatId: 'c1', title: 'Hail', updatedAt: '2026-01-05T10:00:00Z' }, status, fromCache: false });

/** Answers requests by "METHOD /path-ending". A list is used one after the other. */
export function replaceApi(replies) {
  const calls = [];
  vi.stubGlobal('fetch', vi.fn(async (url, options) => {
    calls.push({ url, body: options.body && JSON.parse(options.body) });
    const key = Object.keys(replies).find((name) => {
      const [method, ending] = name.split(' ');
      return method === options.method && url.endsWith(ending);
    });
    const reply = Array.isArray(replies[key]) ? replies[key].shift() : replies[key];
    if (!reply) throw new TypeError('Failed to fetch');
    return reply();
  }));
  return calls;
}
