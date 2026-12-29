# Phase 9: React UI

**What's new:** the assistant in a browser. You see each step while it works, and where every answer comes from.

## Open these files

| File | Shows |
|---|---|
| `src\ui\src\api\readEvents.js` | How a browser reads a stream after a POST request |
| `src\ui\src\state\reply.js` | How single events become an answer |
| `src\ui\src\components\Answer.jsx` | Showing text from a model without running anything in it |
| `src\ui\src\components\citations.js` | How `[2]` becomes a link to source 2 |
| `src\ui\nginx\default.conf.template` | One address for the page and the API, and no buffering |

## Try it

Open <http://127.0.0.1:3000> in two tabs, side by side. Sign in as `maria.lopez` in one and as `ananya.rao` in the other.

1. In both tabs: `What was the net profit in 2025?`
2. As Maria: `What is the deductible for windstorm damage in the home policy?` Read the plan while it works, then click a number in the answer.
3. As Maria: `Remember I prefer Fahrenheit`, then `Weather in Pune?` Open Preferences.
4. As Ananya: `Which customers live in Leeds?` Click one of them.
5. Switch off **Stream answers** and ask something else.
6. Press F5 and open an old chat.

Then stop the API, send a message, start the API and click **Retry**:

```powershell
docker compose stop api
docker compose start api
```

**Point out:**

- Ananya sees the profit, Maria doesn't. The page has no rule for that: the API decides.
- Plan and status appear live, with streaming on or off. The answer comes only after "Checked the answer".
- The network view of the browser (F12) shows no other website.
- With the API stopped, the question stays and can be sent again. The message comes after about 5 seconds.

**Next:** `/phase-10` starts everything with one command, and measures the whole system.
