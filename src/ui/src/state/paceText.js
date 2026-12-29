const pause = 30;

/**
 * Decides how the text of an answer appears. All other events pass through at once, so the steps are live in both cases.
 * isStreaming: the checked text arrives within an instant, so a short pause after each piece makes it readable as it grows.
 * Otherwise the pieces are kept, and shown together at the end.
 */
export async function* paceText(events, isStreaming) {
  let kept = '';
  for await (const event of events) {
    if (event.name === 'text' && !isStreaming) {
      kept += event.data.text;
      continue;
    }
    if (event.name === 'done' && kept) yield { name: 'text', data: { text: kept } };
    yield event;
    if (event.name === 'text') await new Promise((resolve) => { setTimeout(resolve, pause); });
  }
}
