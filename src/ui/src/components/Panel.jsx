import { useLayoutEffect, useRef } from 'react';
import styles from './Panel.module.css';

/**
 * A panel that slides in over the page. side: "left" or "right".
 * The browser's own dialog keeps the keyboard inside, closes on Escape, and gives the focus back afterwards.
 */
export default function Panel({ side, labelledBy, onClose, children }) {
  const dialog = useRef(null);

  useLayoutEffect(() => {
    const element = dialog.current;
    element.showModal();
    return () => element.close();
  }, []);

  return (
    <dialog
      ref={dialog}
      aria-labelledby={labelledBy}
      className={`${styles.panel} ${styles[side]}`}
      onCancel={(event) => { event.preventDefault(); onClose(); }}
      onClose={() => { if (!dialog.current?.open) onClose(); }}
      // The dialog itself is only hit outside its content, on the dimmed page.
      onClick={(event) => { if (event.target === dialog.current) onClose(); }}
    >
      <div className={styles.content}>{children}</div>
    </dialog>
  );
}
