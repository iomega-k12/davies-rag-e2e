/** What an answer looks like while it is on its way, and afterwards. */
export const newReply = (id, question) => ({
  id, role: 'assistant', question, state: 'working', text: '', steps: [], tools: [], sources: [], cards: [],
  status: null, fromCache: false, error: null, createdAt: null,
});

/** A saved message of the API, in the same form. */
export const fromSaved = (message, index) => {
  const id = `saved-${index}`;
  if (message.role === 'user') return { id, role: 'user', text: message.text, createdAt: message.createdAt };
  return { ...newReply(id, null), ...message.details, text: message.text, createdAt: message.createdAt, state: 'done' };
};

/** Adds one event of the stream to a reply. */
export function applyEvent(reply, { name, data }) {
  switch (name) {
    case 'step': return { ...reply, steps: addStep(reply.steps, data) };
    case 'tool': return { ...reply, tools: addTool(reply.tools, data) };
    case 'text': return { ...reply, text: reply.text + data.text };
    case 'sources': return { ...reply, sources: data };
    case 'cards': return { ...reply, cards: data };
    case 'done': return {
      ...reply, state: 'done', status: data.status, fromCache: data.fromCache,
      createdAt: data.chat.updatedAt, steps: reply.steps.filter((step) => step.status === 'done'),
    };
    // A newer API may send events that this version doesn't know.
    default: return reply;
  }
}

/** Only the newest running step is kept, and it ends when it is reported as done. "Write again" also ends "Write". */
function addStep(steps, step) {
  const others = steps.filter((old) => old.status === 'done' || (step.status === 'done' && !step.name.startsWith(old.name)));
  return [...others, step];
}

function addTool(tools, tool) {
  return [...tools.filter((old) => old.callId !== tool.callId), tool];
}
