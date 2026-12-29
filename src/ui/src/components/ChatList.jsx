import { formatAge } from '../text/dates.js';
import IconButton from './IconButton.jsx';
import Notice from './Notice.jsx';
import styles from './ChatList.module.css';

/** The past chats. Used in the sidebar, and in the menu on smaller screens. */
export default function ChatList({ chats, onChosen = () => {} }) {
  const choose = (action) => () => { action(); onChosen(); };
  return (
    <div className={styles.panel}>
      <div className={styles.header}>
        <h2 className={styles.title}>Chats</h2>
        <IconButton kind="accent" icon="add" label="New chat" onClick={choose(chats.startChat)} />
      </div>
      <h3 className={styles.recent}>RECENT</h3>
      {chats.listError && <Notice action="Retry" onAction={chats.loadList}>{chats.listError}</Notice>}
      {chats.list?.length === 0 && <p className={styles.empty}>Your chats appear here.</p>}
      <ul className={styles.list}>
        {chats.list?.map((chat) => {
          const isActive = chat.chatId === chats.activeId;
          return (
            <li key={chat.chatId}>
              <button
                type="button"
                aria-current={isActive || undefined}
                className={`${styles.chat} ${isActive ? styles.active : ''}`}
                onClick={choose(() => chats.openChat(chat.chatId))}
              >
                <span className={styles.name}>{chat.title}</span>
                {isActive && <span className={styles.dot} />}
                <span className={styles.age}>{formatAge(chat.updatedAt)}</span>
              </button>
            </li>
          );
        })}
      </ul>
    </div>
  );
}
