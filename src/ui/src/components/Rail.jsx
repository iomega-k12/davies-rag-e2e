import Icon from './Icon.jsx';
import IconButton from './IconButton.jsx';
import styles from './Rail.module.css';

/** The narrow bar at the far left. On a phone, the header and the menu take over its buttons. */
export default function Rail({ user, theme, onPreferences }) {
  const initials = user.displayName.split(/\s+/).map((name) => name[0]).join('').slice(0, 2).toUpperCase();
  return (
    <nav aria-label="Workspace navigation" className={styles.rail}>
      <div className={styles.group}>
        <span className={styles.logo} title="Customer Assistant"><Icon name="support_agent" size={24} /></span>
        <span className={styles.avatar} title={user.displayName}>{initials}</span>
      </div>
      <div className={styles.group}>
        <IconButton kind="rail" icon="chat_bubble" label="Chats" aria-current="page" />
        <IconButton kind="rail" icon="tune" label="Open preferences" onClick={onPreferences} />
      </div>
      <IconButton kind="rail" icon={theme.isDark ? 'light_mode' : 'dark_mode'} label={theme.isDark ? 'Light mode' : 'Dark mode'} onClick={theme.toggle} />
    </nav>
  );
}
