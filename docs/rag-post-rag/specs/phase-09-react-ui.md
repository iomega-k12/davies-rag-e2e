# Phase 9: React UI

**Status:** built | **Branch:** `phase-09-react-ui`

## Goal

Use the assistant in a browser, with the look of the [mockups](../../ui-mockups/stitch_internal_staff_customer_assistant/customer_assistant_design_system.md), and see where every answer comes from.

## What you will learn

- How a browser reads a stream after a POST request
- How to show sources so that people use them
- Why model output must be displayed carefully

## Screens

| Screen | From the mockup | Changes |
|---|---|---|
| Sign-in | Layout, colours, texts | "Unknown IDs create a new profile" is removed, because unknown IDs are refused. Company SSO stays inactive. Chips for the three sample users, with their region, sign in with one click |
| Chat, light and dark | Rail, chat list, messages, composer | Steps, sources and "From cache" are added. The "Interactive Preview" text is removed |
| Preferences | All eight fields | None |
| Chat on a phone | Menu, chat, composer | The same additions |

The sign-in link "Preview server-offline state" only shows the error message that also appears when the API can't be reached.

### Additions, in the same style

| Part | Shows |
|---|---|
| Plan and status | Above the answer: every step live, with what came out of it, such as "US policies; only auto". It stays open, and can be folded |
| "Stream answers" | A switch next to the message box, on by default. Off: the answer appears all at once. Plan and status are live in both cases |
| Source list | Number, document, page and section. Opens to the text that was used. A number in the answer opens its source |
| Online label | Website and date, clearly different from company documents |
| Generated SQL | Folded, inside its source. Only executives get such sources |
| From cache | A small label |
| Declined answer | Its own quiet style with the closest sources. It isn't an error |

### Cards

| Card | Content |
|---|---|
| Customer matches | Name, customer number and city. Clicking one asks for its details |
| Customer | Contact details, and a link that asks for the policies. The mockup's company and tier don't exist in this data |
| Claim | Number, status and amounts |
| Weather | City, temperature, humidity and local time, and "Weather data by Open-Meteo" |
| Local time | City and time |
| Policies and other rows | A table that scrolls sideways |

## Decisions

| Choice | Reason |
|---|---|
| React with Vite, JavaScript and CSS modules, no component library | As requested, and little to learn before reading the code |
| Design values become CSS variables | One place for light and dark |
| The stream is read with `fetch` | The browser's `EventSource` can't send a POST |
| Answers are shown as Markdown without HTML | Model output could contain a script |
| Links open only for `http` and `https`, in a new tab | A source must not run code |
| Pictures in an answer are left out | Loading one would tell another website who is reading |
| nginx tells the browser to load nothing from elsewhere | A second lock, if the first one ever fails |
| Panels are the browser's own `dialog` | It keeps the keyboard inside, closes on Escape and gives the focus back |
| Fonts and icons are part of the app | It loads nothing from outside, and works the same everywhere |
| The switch changes only how the text appears | The API sends the text after all its checks, within an instant. So the browser shows it piece by piece, or keeps it until it is complete |
| nginx forwards `/api` | The browser sees one address, so no cross-origin rules are needed |
| The signed-in user is kept for one browser tab | Two tabs can show two users side by side, which is ideal for the access demo |

## Files

| Path | Purpose |
|---|---|
| `src\ui\src\api\` | Requests, and the stream reader `readEvents.js` |
| `src\ui\src\state\` | What the app remembers. `reply.js` adds each event of the stream to the answer |
| `src\ui\src\screens\` | `SignIn`, `Chat`, `Preferences` |
| `src\ui\src\components\` | `ChatList`, `Thread`, `AssistantMessage`, `Answer`, `Steps`, `Sources`, `Composer` and smaller parts |
| `src\ui\src\cards\` | One file per card. `recordKind.js` chooses it from the columns |
| `src\ui\src\text\` | Plain words for the names of steps and tools, dates, and the example questions |
| `src\ui\src\styles\tokens.css` | Colours, type, spacing and motion from the design system |
| `src\ui\nginx\default.conf.template` | Files, and `/api` without buffering |
| `src\ui\Dockerfile` | Build with Node, run with nginx without administrator rights |
| `src\ui\public\licences\` | The licences of the fonts and icons |
| `docker-compose.yml`, `.dockerignore` | Changed: `ui` on port 3000. `node_modules` never reaches Docker |

**New packages:** React 19.3.1, Vite 8.4.6, `react-markdown` 10.1.0, `remark-gfm` 4.0.1, Vitest 5.1.2 and Testing Library (all MIT), and the three fonts (OFL 1.1). The icons are single files from Material Symbols (Apache 2.0). The images are Node 24.24.0 and nginx 1.30.6.

**New settings:** none.

## Build steps

1. Project, design values, fonts and icons
2. Sign-in
3. Stream reader with tests, then chat
4. Steps, sources and labels
5. Cards
6. Chat list and reopening a chat
7. Preferences
8. Tablet, phone, keyboard and screen reader
9. nginx, image, documents and demo note

## Automated tests

| Area | Cases |
|---|---|
| Stream reader | One event split over two pieces, two events in one piece, a broken connection |
| Message | A script in an answer isn't run. Source number 2 leads to source 2 |
| Composer | Enter sends, Shift+Enter adds a line, disabled while replying |
| Errors | The question stays, and Retry sends it again |
| Sign-in | Empty, unknown and unreachable each have their message |
| Cards | A click asks for that customer. Amounts in pounds, the time of the city, the weather credit |
| Old chat, preferences | Sources and cards are back. A wrong value is explained next to its field |

Run them in `src\ui` with `npm ci` once, then `npm test`. They need no other service.

## Acceptance checks

| Check | Expected |
|---|---|
| Two tabs, `maria.lopez` and `ananya.rao`, same question about net profit | One declines, one answers |
| Compare with the mockups at 1440, 768 and 390 pixels, light and dark | Same layout and colours, plus the additions |
| Everything by keyboard | Works. Escape closes Preferences, and focus returns |
| Reload, open an old chat | Messages, sources and cards are back |
| "Remember I prefer Fahrenheit", then "Weather in Pune?" | Fahrenheit, and Preferences shows it |
| "Weather in Chennai?" | The five cities are listed |
| Stop the API, send a message | A clear message and Retry |
| Browser network view | No request to any other website |

## Real results

Measured in Microsoft Edge, with the real models and all five containers. Three users asked at the same time.

| Check | Result |
|---|---|
| Net profit in 2025 | `ananya.rao`: $150 million, with its source. `maria.lopez`: no reliable answer |
| Windstorm deductible | Both editions of the policy, in 10.2 s. The number opened the right source |
| "Remember I prefer Fahrenheit", then "Weather in Pune?" | 68 °F, and Preferences shows Fahrenheit |
| "Weather in Chennai?" | The five cities are listed |
| Customers in Leeds, then a click on one | Two cards, then the contact details |
| Claims in review | Four cards with amounts in pounds |
| "Stream answers" on | 8 steps from second 1.5 to 6.9, then the text grew from 9.2 to 9.7 s |
| "Stream answers" off | 9 steps from second 2.0 to 10.0, then the whole text at once |
| Reload, then open an old chat | Messages and sources are back |
| API stopped while a chat was open | A message with Retry after 5.5 s. When the API was back, Retry got the answer |
| Escape in the menu and in Preferences | Both close, and the focus returns to their button |
| Requests to other websites | None |
| Layout | Compared by eye with the mockups: chat at 1440 pixels in light and dark, chat and Preferences at 390 in light, Preferences at 768 in dark |

Two mistakes were found this way, and fixed. In a long chat the whole page scrolled away, because texts for screen readers stretched it. And with a stopped API, nginx tried for up to a minute before it gave up.

Known weak spots:

| Weak spot | Effect |
|---|---|
| Long lists from the database are written as one paragraph above their cards | The same facts twice. The cards are easier to read |
| Some answers have more sources than they need, for example eight for one deductible | A long list under a short answer |
| A reload during an answer cancels it | The question has to be asked again |
| Browsers other than Edge weren't tried | Safari on an iPhone could look different |

Left for the full test in phase 10: a real screen reader, every action by keyboard only, the remaining sizes in both themes, an online source, and generated SQL in the browser.

## Common questions

**Why not TypeScript?**
JavaScript was chosen to keep the UI simple for C# learners.

**Why show the steps?**
Checking takes time. People wait more calmly when they see what is happening, and students can follow the pipeline.
