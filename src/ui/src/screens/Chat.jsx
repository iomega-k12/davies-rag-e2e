import { useState } from 'react';
import Button from '../components/Button.jsx';
import ChatHeader from '../components/ChatHeader.jsx';
import ChatList from '../components/ChatList.jsx';
import Composer from '../components/Composer.jsx';
import IconButton from '../components/IconButton.jsx';
import Panel from '../components/Panel.jsx';
import Rail from '../components/Rail.jsx';
import Thread from '../components/Thread.jsx';
import { useChats } from '../state/useChats.js';
import { useStreaming } from '../state/useStreaming.js';
import { examplesFor } from '../text/examples.js';
import Preferences from './Preferences.jsx';
import styles from './Chat.module.css';

export default function Chat({ user, theme, onSwitchUser }) {
  const [isStreaming, setIsStreaming] = useStreaming();
  const chats = useChats(user.userId, isStreaming);
  // Which panel lies over the page: "menu", "preferences" or none.
  const [panel, setPanel] = useState(null);
  const closePanel = () => setPanel(null);

  return (
    <div className={styles.screen}>
      <Rail user={user} theme={theme} onPreferences={() => setPanel('preferences')} />
      <aside aria-label="Past chats" className={styles.sidebar}><ChatList chats={chats} /></aside>
      <div className={styles.chat}>
        <ChatHeader
          title={chats.title} user={user} onMenu={() => setPanel('menu')} onNewChat={chats.startChat}
          onPreferences={() => setPanel('preferences')} onSwitchUser={onSwitchUser}
        />
        <Thread key={chats.activeId} thread={chats.thread} isReplying={chats.isReplying} onSend={chats.send} onRetry={chats.retry} onReload={chats.reloadChat} />
        <Composer
          key={`composer-${chats.activeId}`} examples={examplesFor(user)} isReplying={chats.isReplying || chats.thread.state !== 'ready'} onSend={chats.send}
          isStreaming={isStreaming} onStreamingChange={setIsStreaming}
        />
      </div>

      {panel === 'menu' && (
        <Panel side="left" labelledBy="menu-title" onClose={closePanel}>
          <div className={styles.menu}>
            <div className={styles.menuTop}>
              <h2 id="menu-title" className="sr-only">Past chats</h2>
              <IconButton icon="close" label="Close menu" onClick={closePanel} />
            </div>
            <ChatList chats={chats} onChosen={closePanel} />
            <div className={styles.menuBottom}>
              <Button icon={theme.isDark ? 'light_mode' : 'dark_mode'} onClick={theme.toggle}>{theme.isDark ? 'Light mode' : 'Dark mode'}</Button>
              <Button icon="logout" onClick={onSwitchUser}>Switch user</Button>
            </div>
          </div>
        </Panel>
      )}
      {panel === 'preferences' && <Preferences user={user} onClose={closePanel} />}
    </div>
  );
}
