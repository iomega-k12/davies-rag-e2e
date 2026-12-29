import { useId } from 'react';
import Cards from '../cards/Cards.jsx';
import Answer from './Answer.jsx';
import Badges from './Badges.jsx';
import Icon from './Icon.jsx';
import Notice from './Notice.jsx';
import Sources from './Sources.jsx';
import Steps from './Steps.jsx';
import { showSource } from './showSource.js';
import styles from './AssistantMessage.module.css';

/** An answer with everything that belongs to it: steps, cards and sources. */
export default function AssistantMessage({ reply, isBusy, onSend, onRetry }) {
  const id = useId();
  if (reply.state === 'failed')
    return <Notice title="No answer" action={isBusy ? null : 'Retry'} onAction={onRetry}>{reply.error}</Notice>;

  const isRefused = reply.status === 'declined' || reply.status === 'stopped';
  return (
    <div className={styles.reply}>
      {/* First what the assistant planned and did, then the answer. */}
      <Steps reply={reply} />
      <Badges reply={reply} />
      {/* A screen reader reads the answer once it is complete. The steps have their own, shorter announcement. */}
      <div aria-live="polite" aria-busy={reply.state === 'working'}>
        {reply.text && (
          <div className={`${styles.bubble} ${isRefused ? styles.refused : ''}`}>
            <span className="sr-only">The assistant said:</span>
            {isRefused && <p className={styles.reason}><Icon name="error" size={18} />{reply.status === 'declined' ? 'No reliable answer found' : 'Not answered'}</p>}
            <Answer text={reply.text} sources={reply.sources} onCite={(number) => showSource(id, number)} />
            <Cards cards={reply.cards} isBusy={isBusy} onSend={onSend} />
          </div>
        )}
      </div>
      {reply.sources.length > 0 && <Sources id={id} sources={reply.sources} title={reply.status === 'declined' ? 'Closest sources' : 'Sources'} />}
    </div>
  );
}
