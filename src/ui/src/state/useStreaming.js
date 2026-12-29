import { useState } from 'react';

const key = 'customer-assistant.streaming';

/** Whether an answer appears piece by piece or all at once. The steps are always shown live. */
export function useStreaming() {
  const [isOn, setIsOn] = useState(() => localStorage.getItem(key) !== 'off');
  const change = (value) => {
    localStorage.setItem(key, value ? 'on' : 'off');
    setIsOn(value);
  };
  return [isOn, change];
}
