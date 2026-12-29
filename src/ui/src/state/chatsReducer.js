import { applyEvent, fromSaved, newReply } from './reply.js';

/**
 * All chats of the user.
 * list: the past chats, or null while they load. threads: the messages of every chat that was opened.
 * Each action names its chat, so an answer arrives in the right one even if the user looks at another.
 */
export const newState = () => {
  const id = crypto.randomUUID();
  return { list: null, listError: null, activeId: id, threads: { [id]: readyThread() } };
};

const readyThread = (messages = []) => ({ state: 'ready', messages, error: null });

export function chatsReducer(state, action) {
  switch (action.type) {
    case 'list-loaded': return { ...state, list: action.list, listError: null };
    case 'list-failed': return { ...state, listError: action.error };
    case 'list-retried': return { ...state, listError: null };
    case 'chat-started': return { ...setThread(state, action.chatId, readyThread()), activeId: action.chatId };
    case 'chat-chosen': return { ...state, activeId: action.chatId };
    case 'chat-loading': return setThread(state, action.chatId, { state: 'loading', messages: [], error: null });
    case 'chat-loaded': return setThread(state, action.chatId, readyThread(action.chat.messages.map(fromSaved)));
    case 'chat-failed': return setThread(state, action.chatId, { state: 'failed', messages: [], error: action.error });
    case 'sent': return changeMessages(state, action.chatId, (messages) => [...messages, action.question, newReply(action.replyId, action.question.text)]);
    case 'retried': return changeReply(state, action, (reply) => newReply(reply.id, reply.question));
    case 'event': return addToList(changeReply(state, action, (reply) => applyEvent(reply, action.event)), action.event);
    case 'reply-failed': return changeReply(state, action, (reply) => ({ ...newReply(reply.id, reply.question), state: 'failed', error: action.error }));
    default: throw new Error(`Unknown action: ${action.type}`);
  }
}

/** A chat is saved with its reply, so "done" brings its title and moves it to the top. */
function addToList(state, event) {
  if (event.name !== 'done') return state;
  const { chat } = event.data;
  return { ...state, list: [chat, ...(state.list ?? []).filter((old) => old.chatId !== chat.chatId)] };
}

const setThread = (state, chatId, thread) => ({ ...state, threads: { ...state.threads, [chatId]: thread } });

const changeMessages = (state, chatId, change) =>
  setThread(state, chatId, { ...state.threads[chatId], messages: change(state.threads[chatId].messages) });

const changeReply = (state, { chatId, replyId }, change) =>
  changeMessages(state, chatId, (messages) => messages.map((message) => (message.id === replyId ? change(message) : message)));
