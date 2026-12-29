import { describe, expect, it } from 'vitest';
import { sendMessage } from '../src/api/assistant.js';
import { readEvents } from '../src/api/readEvents.js';
import { doneEvent, event, replaceApi, streamOf } from './fakeApi.js';

const readAll = async (events) => {
  const all = [];
  for await (const one of events) all.push(one);
  return all;
};

describe('readEvents', () => {
  it('puts an event together that arrives in two pieces', async () => {
    const whole = event('text', { text: 'Hail' });
    expect(await readAll(readEvents(streamOf(whole.slice(0, 20), whole.slice(20))))).toEqual([{ name: 'text', data: { text: 'Hail' } }]);
  });

  it('finds two events in one piece', async () => {
    const found = await readAll(readEvents(streamOf(event('step', { name: 'Plan' }) + event('text', { text: 'x' }))));
    expect(found.map((one) => one.name)).toEqual(['step', 'text']);
  });

  it('keeps a letter whole that is cut in the middle', async () => {
    const bytes = new TextEncoder().encode(event('text', { text: '67 °F' }));
    const cut = bytes.indexOf(0xc2) + 1;
    expect((await readAll(readEvents(streamOf(bytes.slice(0, cut), bytes.slice(cut)))))[0].data.text).toBe('67 °F');
  });

  it('reads Windows line endings', async () => {
    const pieces = [...event('text', { text: 'x' }).replaceAll('\n', '\r\n')];
    expect(await readAll(readEvents(streamOf(...pieces)))).toHaveLength(1);
  });
});

describe('sendMessage', () => {
  const send = (...pieces) => {
    replaceApi({ 'POST /stream': () => streamOf(...pieces) });
    return readAll(sendMessage('maria.lopez', 'c1', 'Hail?'));
  };

  it('ends with "done"', async () => {
    expect((await send(event('text', { text: 'x' }), doneEvent())).at(-1).name).toBe('done');
  });

  it('reports a stream that breaks off', async () => {
    await expect(send(event('text', { text: 'x' }))).rejects.toThrow('The connection was lost');
  });

  it('reports the problem that the API sends', async () => {
    await expect(send(event('error', { message: 'Not now.' }))).rejects.toThrow('Not now.');
  });
});
