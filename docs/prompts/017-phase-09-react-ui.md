# 017: Phase 9, React UI

**Adds:** the assistant in a browser | **Branch:** `phase-09-react-ui` | **Outcome:** built

Specification: [phase-09-react-ui.md](../rag-post-rag/specs/phase-09-react-ui.md)

## Demo prompt

**Use this in front of participants.** It only switches to the finished phase. In Claude Code, `/phase-09` does the same.

```text
This is a live demo. Phase 9 (React UI) is already built on its own branch.
Run this once in a terminal, from the repository folder (in Claude Code, use the Bash tool):

    pwsh -NoProfile -File scripts/demo/switch-phase.ps1 9

Then show me the demo note that it printed. Don't run the commands in it, I will.
If it says "Stopped", show me the reason and wait.
Don't write, change, commit, stash or delete anything.
```

## Build prompt

**This starts a real build. Don't use it in a demo.** It shows how the phase is made.

```text
Build phase 9 of Stage B: the assistant in a browser.

Read first:
- docs\rag-post-rag\specs\phase-09-react-ui.md
- docs\rag-post-rag\requirements.md and architecture.md
- docs\plans\stage-b-plan.md

Before you change anything:
- Create the branch phase-09-react-ui from phase-08-rest-api
- Ask me the open points under "To confirm before building", as multiple-choice questions
- Check the current versions and licences of new packages and images

Build, in the order of the specification:
- All mockup screens in `src\ui` with React, Vite and JavaScript
- Steps, sources, online labels and "From cache"
- Customer, claim and weather cards
- Light and dark, three screen sizes, keyboard and screen reader
- The container image with nginx

Not in this phase:
- TypeScript and component libraries
- Loading anything from other websites

Rules:
- One class per file. Reuse Rag.Core, and don't copy RAG logic
- Access is decided in code, never by a model
- Automated tests never call an outside service
- Never print, log or commit values from .env

Finished when:
- The same layout as the mockups at 1440, 768 and 390 pixels, plus the listed additions
- The build has no warnings, all tests pass, and the acceptance checks are done
- The specification matches the code and shows real output
- docs\rag-post-rag\demo\phase-09.md exists, and this file holds the decisions and results

Then report the real results, including misses, and stop for my review.
Commit only when I ask.
```

**Services in this phase:** qdrant, redis, sqlserver, api, ui

## Questions and decisions

The request was "lets complete the next phase", right after phase 8 was committed.

| Question | Decision |
|---|---|
| How should the UI credit Open-Meteo for the weather data? | A small line on the weather card, with a link |
| Always show the complete planning and status before the answer, with streaming on or off (request during the review) | Steps stay open above the answer. A new switch "Stream answers", on by default |
| Sample users and regions as chips, so nobody has to type (request after the review) | Three chips on the sign-in screen. A click signs in |
| The services had been shut down meanwhile. Start them for the check? | Yes |

These details were decided while building:

| Topic | Built | Reason |
|---|---|---|
| Labels such as "Looked up customers" | Made from the cards, not from the tool events | Only the cards are saved, so a reopened chat looks the same |
| Leaving a chat during an answer | The answer goes on, and appears in its own chat | Nothing is lost by looking something up |
| Example questions | One more than in the mockup, different for each group of users | The mockup's examples show nothing about policies |
| Language in Preferences | A note that answers stay in English | The decision of phase 8 would otherwise look like a mistake |
| Theme and "Switch user" on a phone | In the menu | The mockup has no place for them |

## Found while building

| Finding | Action |
|---|---|
| In a long chat the whole page scrolled, and the header disappeared | The area with the messages now contains the hidden texts for screen readers |
| With a stopped API, nginx kept trying for up to a minute | It gives up after 5 seconds |
| The label "In review" couldn't be seen as a label in dark mode | A lighter background |

## Checks

| Check | Result |
|---|---|
| Automated tests of the UI | 31 of 31 passed |
| Tests of the library and the API | Not repeated, because their code didn't change |
| Real questions in Microsoft Edge, by three users | All as expected, 5 to 10 seconds |
| Requests to other websites | None |

Details, weak spots and what is left for phase 10 are in the [specification](../rag-post-rag/specs/phase-09-react-ui.md#real-results).
