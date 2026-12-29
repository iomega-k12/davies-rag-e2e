import { useEffect, useState } from 'react';

const key = 'customer-assistant.theme';

/** Light or dark: the user's choice, or else the setting of the computer. */
export function useTheme() {
  const [name, setName] = useState(() => localStorage.getItem(key) ?? (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'));

  useEffect(() => {
    document.documentElement.dataset.theme = name;
  }, [name]);

  const toggle = () => {
    const next = name === 'dark' ? 'light' : 'dark';
    localStorage.setItem(key, next);
    setName(next);
  };
  return { isDark: name === 'dark', toggle };
}
