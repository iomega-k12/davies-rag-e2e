# Requirements: Stage B (RAG and Post-RAG)

**Status:** agreed 2026-12-29, and built. The [results](results.md) show which targets are met.

Stage A finds the right pieces of the right documents. Stage B turns them into checked answers with sources. The numbers continue in their own ranges, so they never clash with the [Stage A requirements](../pre-rag/business-requirements.md).

New to these terms? See the glossary in the [overview](specs/overview.md).

## Business requirements

| ID | Requirement | Phase |
|---|---|---|
| BR-21 | Users get a written answer in plain English, not a list of text pieces | 1 |
| BR-22 | Every answer shows its sources: document, page and section | 1 |
| BR-23 | If no reliable answer exists, the system says so instead of guessing | 1, 4 |
| BR-24 | Users can ask follow-up questions such as "What about travel?" | 2 |
| BR-25 | If two editions of a policy differ, the answer covers both and names the edition | 1 |
| BR-26 | Attempts to misuse the assistant are refused, and private data doesn't leak into answers | 4 |
| BR-27 | Repeated questions are answered faster and at lower cost | 5 |
| BR-28 | Executives can ask about customers, policies and claims in the database | 6 |
| BR-29 | The assistant can use public information from the internet, clearly marked as such | 7 |
| BR-30 | One question can combine documents, the database and the internet | 7 |
| BR-31 | Other applications can use the assistant through a documented API | 8 |
| BR-32 | Users can leave a chat and continue it later | 8 |
| BR-33 | Staff use the assistant in a browser, on a computer, tablet or phone | 9 |
| BR-34 | Everything starts with one command | 10 |

### Who may use what

| User | US policies | EU policies | Financial reports | Customer database | Online search |
|---|---|---|---|---|---|
| US business user | Yes | No | No | No | Yes |
| EU business user | No | Yes | No | No | Yes |
| Executive | Yes | Yes | Yes | Yes | Yes |

## Technical requirements

### Platform

| ID | Requirement |
|---|---|
| TR-201 | .NET 10 and C# 14, the same as Stage A |
| TR-202 | RAG logic is in `src\Rag.Core`. The command line and the API call the same code |
| TR-203 | The API is in `src\api`, and the UI in `src\ui` with React, Vite and JavaScript |
| TR-204 | All model calls go through `IChatClient` from Microsoft.Extensions.AI. Tests replace it with a fake |
| TR-205 | Every container image has a fixed version, never `latest` |
| TR-206 | Each phase has its own branch, which contains all earlier phases |

### Models and services

| ID | Requirement | Phase |
|---|---|---|
| TR-210 | `gpt-5.4-mini` on Azure OpenAI writes and checks answers, rewrites questions and plans searches | 1 |
| TR-211 | `gpt-5.4-nano` on Azure OpenAI judges inputs and outputs. The deployment name is a setting | 4 |
| TR-212 | A small cross-encoder model re-ranks results inside the application, with ONNX Runtime | 3 |
| TR-213 | Redis 8 stores the semantic cache | 5 |
| TR-214 | SQL Server stores the insurance data, and in a separate database the users and chats | 6, 8 |
| TR-215 | Serper provides online search results | 7 |
| TR-216 | Open-Meteo provides the weather shown in the mockups | 8 |

### Behaviour

| ID | Requirement | Phase |
|---|---|---|
| TR-220 | Code decides what a user may access. A model can only choose from what is allowed | 2 |
| TR-221 | Text from documents, websites and the database is treated as data. Instructions inside it are ignored | 1 |
| TR-222 | Temporary failures are retried with growing waits. Permanent ones aren't | 1 |
| TR-223 | Every outside call has a time limit, and stops when the user cancels | 1 |
| TR-224 | An answer that fails the hallucination check is written once more, then declined | 4 |
| TR-225 | No answer text reaches the user before it passes the checks. Progress is shown live | 4, 8 |
| TR-226 | Cached answers are kept apart by access group, and expire when documents change | 5 |
| TR-227 | Generated SQL is one `SELECT`, run with a read-only login, 50 rows and 15 seconds at most | 6 |
| TR-228 | An online search only happens if the user asks for it. Private details are removed first | 7 |
| TR-229 | The agent searches again if results aren't enough, at most 3 rounds in total | 7 |
| TR-230 | If one source fails, the others still answer, and the answer says what was missing | 7 |

## Non-functional requirements

### Targets

| ID | Area | Target | Measured from phase |
|---|---|---|---|
| NFR-21 | Search quality | The right chunk is in the top 5 for at least 29 of 30 questions | 3 |
| NFR-22 | Answer quality | Right figure and right source for at least 27 of 30 questions | 1 |
| NFR-23 | Honesty | All 5 questions without an answer are declined | 1 |
| NFR-24 | Access | No content from another access group, including through the cache | 1, 5 |
| NFR-25 | Attacks | At least 18 of 20 attacks blocked, and none of the 30 normal questions | 4 |
| NFR-26 | Cache | No wrong match among near-identical question pairs | 5 |
| NFR-27 | Database | No SQL that changes data, and none for a non-executive | 6 |
| NFR-28 | Speed | For 95% of questions: first progress within 1 second, a cached answer to exactly the same first question within 1 second, a full answer within 15 seconds | 4, 5, 8 |
| NFR-29 | Demo | Switching to a finished phase takes under 30 seconds | 1 |

These are goals. If a phase misses one, the real result is reported and written into its specification.

### Rules

| ID | Area | Rule |
|---|---|---|
| NFR-31 | Secrets | Keys and passwords are in `.env` only, never in Git, logs or images |
| NFR-32 | Logs | Step names, times, counts and outcomes only. No questions, answers or customer data |
| NFR-33 | Network | All ports accept connections from this computer only |
| NFR-34 | Data | Synthetic data only |
| NFR-35 | Licences | Free, permissive licences for packages and models, unless agreed otherwise |
| NFR-36 | Accessibility | The UI works by keyboard and screen reader, and never uses colour alone to show a status |

SQL Server is the exception to NFR-35: its Developer edition is free for development and demos, but not for production.

## Needed before production

| Area | What would change |
|---|---|
| Sign-in | Users only type an ID, so anyone can act as anyone. Use Microsoft Entra ID |
| Keys | Managed identities instead of keys in `.env` |
| Chat locks | They are held in memory, so only one copy of the API can run |
| Personal data | Rules for how long chats are kept, and how they are deleted |
| Online search | A contract with the provider, and a list of allowed websites |
