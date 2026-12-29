import { useCallback, useEffect, useReducer, useRef } from 'react';
import { getChat, listChats, sendMessage } from '../api/assistant.js';
import { chatsReducer, newState } from './chatsReducer.js';
import { paceText } from './paceText.js';

/** The chats of one user, and everything that can be done with them. */
export function useChats(userId, isStreaming) {
  const [state, dispatch] = useReducer(chatsReducer, undefined, newState);
  // Everything still running is cancelled when the user leaves the screen.
  const leaving = useRef(new AbortController());

  const loadList = useCallback(async () => {
    const { signal } = leaving.current;
    dispatch({ type: 'list-retried' });
    try {
      dispatch({ type: 'list-loaded', list: await listChats(userId, signal) });
    } catch (error) {
      if (!signal.aborted) dispatch({ type: 'list-failed', error: error.message });
    }
  }, [userId]);

  useEffect(() => {
    leaving.current = new AbortController();
    loadList();
    return () => leaving.current.abort();
  }, [loadList]);

  const loadChat = async (chatId) => {
    const { signal } = leaving.current;
    dispatch({ type: 'chat-loading', chatId });
    try {
      dispatch({ type: 'chat-loaded', chatId, chat: await getChat(userId, chatId, signal) });
    } catch (error) {
      if (!signal.aborted) dispatch({ type: 'chat-failed', chatId, error: error.message });
    }
  };

  const openChat = (chatId) => {
    dispatch({ type: 'chat-chosen', chatId });
    if (!state.threads[chatId]) loadChat(chatId);
  };

  const startChat = () => dispatch({ type: 'chat-started', chatId: crypto.randomUUID() });

  const follow = async (chatId, replyId, text) => {
    const { signal } = leaving.current;
    try {
      for await (const event of paceText(sendMessage(userId, chatId, text, signal), isStreaming)) {
        if (signal.aborted) return;
        dispatch({ type: 'event', chatId, replyId, event });
      }
    } catch (error) {
      if (!signal.aborted) dispatch({ type: 'reply-failed', chatId, replyId, error: error.message });
    }
  };

  const send = (text) => {
    const chatId = state.activeId;
    const replyId = crypto.randomUUID();
    const question = { id: crypto.randomUUID(), role: 'user', text, createdAt: new Date().toISOString() };
    dispatch({ type: 'sent', chatId, replyId, question });
    follow(chatId, replyId, text);
  };

  const retry = (reply) => {
    const chatId = state.activeId;
    dispatch({ type: 'retried', chatId, replyId: reply.id });
    follow(chatId, reply.id, reply.question);
  };

  const thread = state.threads[state.activeId];
  return {
    list: state.list,
    listError: state.listError,
    activeId: state.activeId,
    title: state.list?.find((chat) => chat.chatId === state.activeId)?.title ?? 'New chat',
    thread,
    isReplying: thread.messages.some((message) => message.state === 'working'),
    loadList, openChat, startChat, send, retry,
    reloadChat: () => loadChat(state.activeId),
  };
}
