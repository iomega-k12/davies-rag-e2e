import { useEffect, useRef } from 'react';
import AssistantMessage from './AssistantMessage.jsx';
import Notice from './Notice.jsx';
import UserMessage from './UserMessage.jsx';
import Welcome from './Welcome.jsx';
import styles from './Thread.module.css';

/** The messages of a chat. */
export default function Thread({ thread, isReplying, onSend, onRetry, onReload }) {
  const lastQuestion = useRef(null);
  const { messages } = thread;
  const last = messages.at(-1);
  const lastQuestionId = messages.findLast((message) => message.role === 'user')?.id;

  // Shows the newest question at the top, so an answer is read from its beginning. A short chat just stays at its end.
  useEffect(() => {
    lastQuestion.current?.scrollIntoView({ block: 'start', behavior: 'smooth' });
  }, [lastQuestionId, last?.state]);

  return (
    <main className={styles.scroll}>
      <div className={styles.thread}>
        {thread.state === 'loading' && <p role="status" className={styles.loading}>Opening the chat...</p>}
        {thread.state === 'failed' && <Notice action="Retry" onAction={onReload}>{thread.error}</Notice>}
        {thread.state === 'ready' && messages.length === 0 && <Welcome />}
        {messages.map((message) => (message.role === 'user' ? (
          <div key={message.id} ref={message.id === lastQuestionId ? lastQuestion : null} className={styles.question}>
            <UserMessage message={message} />
          </div>
        ) : (
          <AssistantMessage key={message.id} reply={message} isBusy={isReplying} onSend={onSend} onRetry={() => onRetry(message)} />
        )))}
      </div>
    </main>
  );
}
