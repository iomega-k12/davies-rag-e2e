# Phase 9: React UI

**Status:** planned | **Branch:** `phase-09-react-ui`

## Goal

Use the assistant in a browser, with the look of the [mockups](../../ui-mockups/stitch_internal_staff_customer_assistant/customer_assistant_design_system.md), and see where every answer comes from.

## What you will learn

- How a browser reads a stream after a POST request
- How to show sources so that people use them
- Why model output must be displayed carefully

## Screens

| Screen | From the mockup | Changes |
|---|---|---|
| Sign-in | Layout, colours, texts | "Unknown IDs create a new profile" is removed, because unknown IDs are refused. Company SSO stays inactive |
| Chat, light and dark | Rail, chat list, messages, composer | Steps, sources and "From cache" are added. The "Interactive Preview" text is removed |
| Preferences | All eight fields | None |
| Chat on a phone | Menu, chat, composer | The same additions |

The sign-in link "Preview server-offline state" only shows the error message that also appears when the API can't be reached.

### Additions, in the same style

| Part | Shows |
|---|---|
| Step labels | "Searching US policies", "Checking the answer". They fold into one line when finished |
| Source list | Number, document, page and section. Opens to the text that was used |
| Online label | Website and date, clearly different from company documents |
| Generated SQL | Folded, for executives |
| From cache | A small label |
| Declined answer | Its own quiet style with the closest sources. It isn't an error |

### Cards

| Card | Content |
|---|---|
| Customer matches | Name, customer number and city. Clicking one asks for its details |
| Customer | Contact details, and their policies. The mockup's company and tier don't exist in this data |
| Claim | Number, status and amounts |
| Weather | City, temperature and local time |

## Decisions

| Choice | Reason |
|---|---|
| React with Vite, JavaScript and CSS modules, no component library | As requested, and little to learn before reading the code |
| Design values become CSS variables | One place for light and dark |
| The stream is read with `fetch` | The browser's `EventSource` can't send a POST |
| Answers are shown as Markdown without HTML | Model output could contain a script |
| Links open only for `http` and `https`, in a new tab | A source must not run code |
| Fonts and icons are part of the app | It loads nothing from outside, and works the same everywhere |
| nginx forwards `/api` | The browser sees one address, so no cross-origin rules are needed |
| The signed-in user is kept for one browser tab | Two tabs can show two users side by side, which is ideal for the access demo |

## Files

| Path | Purpose |
|---|---|
| `src\ui\src\api\` | Requests and the stream reader |
| `src\ui\src\screens\` | `SignIn`, `Chat`, `Preferences` |
| `src\ui\src\components\` | `ChatList`, `Message`, `Steps`, `Sources`, `Composer`, cards |
| `src\ui\src\styles\tokens.css` | Colours, type, spacing and motion from the design system |
| `src\ui\nginx\default.conf.template` | Files, and `/api` without buffering |
| `src\ui\Dockerfile` | Build with Node, run with nginx without administrator rights |
| `docker-compose.yml`, `.dockerignore` | Changed: `ui` on port 3000. `node_modules` never reaches Docker |

**New packages:** React, Vite, a Markdown renderer, the three fonts, Vitest and Testing Library. Versions and licences are checked when the phase starts.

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

## To confirm before building

- Open-Meteo asks for credit under its data licence. Recommended: a small "Weather data by Open-Meteo" on the weather card.

## Common questions

**Why not TypeScript?**
JavaScript was chosen to keep the UI simple for C# learners.

**Why show the steps?**
Checking takes time. People wait more calmly when they see what is happening, and students can follow the pipeline.
