import Button from './Button.jsx';
import Icon from './Icon.jsx';
import IconButton from './IconButton.jsx';
import styles from './ChatHeader.module.css';

/** The title of the chat and the user. On a phone it turns into the dark bar of the mockup. */
export default function ChatHeader({ title, user, onMenu, onNewChat, onPreferences, onSwitchUser }) {
  return (
    <header className={styles.header}>
      <IconButton className={styles.menu} icon="menu" label="Open past chats" onClick={onMenu} />
      <div className={styles.titles}>
        <h1 className={styles.title}>{title}</h1>
        <span className={styles.subtitle}>Customer Assistant · {user.group}</span>
        <span className={styles.phoneUser}>{user.userId}</span>
      </div>
      <span className={styles.user}><Icon name="person" size={14} />{user.userId}</span>
      <Button className={styles.wide} icon="tune" onClick={onPreferences}>Preferences</Button>
      <button type="button" className={`${styles.wide} ${styles.switch}`} onClick={onSwitchUser}>Switch user</button>
      <IconButton className={styles.phone} kind="accent" icon="add" label="New chat" onClick={onNewChat} />
      <IconButton className={`${styles.phone} ${styles.dark}`} kind="rail" icon="tune" label="Preferences" onClick={onPreferences} />
    </header>
  );
}
