/**
 * Reads server-sent events from a response. The browser's own EventSource can't send a POST.
 *
 * The network cuts the stream anywhere, even inside a word or a letter such as "é".
 * So text is collected until an empty line shows that an event is complete.
 */
export async function* readEvents(response) {
  const reader = response.body.getReader();
  const decoder = new TextDecoder();
  let waiting = '';
  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) return;

      waiting += decoder.decode(value, { stream: true }).replaceAll('\r', '');
      const parts = waiting.split('\n\n');
      waiting = parts.pop();
      for (const part of parts) {
        const event = parseEvent(part);
        if (event) yield event;
      }
    }
  } finally {
    // Also runs if the caller stops early. The API then stops working on the answer.
    reader.cancel().catch(() => {});
  }
}

function parseEvent(part) {
  let name = 'message';
  const data = [];
  for (const line of part.split('\n')) {
    if (line.startsWith('event:')) name = line.slice(6).trim();
    else if (line.startsWith('data:')) data.push(line.slice(5));
  }
  return data.length > 0 ? { name, data: JSON.parse(data.join('\n')) } : null;
}
