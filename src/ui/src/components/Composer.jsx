import { useEffect, useRef, useState } from 'react';
import Icon from './Icon.jsx';
import styles from './Composer.module.css';

/** The box for a message. Enter sends it, Shift+Enter starts a new line. */
export default function Composer({ examples, isReplying, onSend, isStreaming, onStreamingChange }) {
  const [text, setText] = useState('');
  const box = useRef(null);
  const canSend = !isReplying && text.trim() !== '';

  // The box grows with the text, up to the height set in the CSS.
  useEffect(() => {
    box.current.style.height = 'auto';
    box.current.style.height = `${box.current.scrollHeight}px`;
  }, [text]);

  const send = (event) => {
    event.preventDefault();
    if (!canSend) return;
    onSend(text.trim());
    setText('');
  };
  const onKeyDown = (event) => {
    // While someone writes Japanese, for example, Enter only confirms a word.
    if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) send(event);
  };

  return (
    <footer className={styles.footer}>
      <div className={styles.above}>
        <div className={styles.examples}>
          <span>Try:</span>
          {examples.map((example) => (
            <button key={example} type="button" disabled={isReplying} onClick={() => onSend(example)}>{example}</button>
          ))}
        </div>
        <label className={styles.streaming} title="Off: the answer appears all at once. The steps are always shown live.">
          <input type="checkbox" role="switch" checked={isStreaming} onChange={(event) => onStreamingChange(event.target.checked)} />
          Stream answers
        </label>
      </div>
      <form className={styles.form} onSubmit={send}>
        <label htmlFor="message" className="sr-only">Message Customer Assistant</label>
        <textarea
          id="message" ref={box} rows="1" autoFocus placeholder="Your message..."
          value={text} onChange={(event) => setText(event.target.value)} onKeyDown={onKeyDown}
        />
        <button type="submit" className={styles.send} disabled={!canSend} aria-label="Send message" title="Send message">
          <Icon name="send" />
        </button>
      </form>
    </footer>
  );
}
