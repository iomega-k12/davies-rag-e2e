# Student guide

From an empty computer to an assistant that you understand. You know C#, but you don't need to know anything about RAG.

| Part | What you do |
|---|---|
| [1. Install](#1-install) | Install the tools and get access to Azure |
| [2. Start](#2-start) | Get the code, fill in the settings, start everything |
| [3. Look around](#3-look-around) | Use the finished assistant in the browser |
| [4. The basics](#4-the-basics) | See RAG in one file |
| [5. Phase by phase](#5-phase-by-phase) | Go back to the start and watch the assistant grow |
| [6. Finish](#6-finish) | Measure it, change something, clean up |

**What is RAG?** Retrieval-Augmented Generation. A language model knows nothing about your company's documents. So a program first *retrieves* the right pieces of text, *augments* the question with them, and only then lets the model *generate* an answer.

Everything in this project is invented: the insurer, its documents and its customers.

## 1. Install

The project is built and tested on Windows 11. Install:

| Tool | Why | Check |
|---|---|---|
| [Git](https://git-scm.com/downloads) | Get the code, and switch between phases | `git --version` |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | Runs the databases, the API and the page | `docker info` |
| [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows) | Runs the scripts. The PowerShell that comes with Windows is too old | `pwsh --version` |
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), 10.0.302 or later | Runs the samples and the console app | `dotnet --version` |
| [VS Code](https://code.visualstudio.com/), up to date | Read the code. GitHub Copilot or Claude Code is useful, but not needed | |

You also need an **Azure OpenAI** resource with three deployments. Ask your trainer whether there is one for the course, or create your own:

| Model | Job |
|---|---|
| `text-embedding-3-small` | Turns text into numbers, so that similar meanings can be found |
| `gpt-5.4-mini` | Plans and writes |
| `gpt-5.4-nano` | Checks questions and answers |

Azure charges for each question. A key from [Serper](https://serper.dev) is optional, and needed only for online search.

## 2. Start

1. Get the code. Your trainer gives you the address:

   ```powershell
   git clone <address> enterprise-rag
   cd enterprise-rag
   ```

2. Create your settings file, and open it:

   ```powershell
   Copy-Item .env.example .env
   code .env
   ```

3. Fill in the endpoint, the key and the names of your three deployments. Keep the ending `/openai/v1/` of the endpoint. Leave the three `SQL_..._PASSWORD` settings empty, because the next step creates them.

   **Never share or commit `.env`.** It holds your key. Git ignores the file.

4. Start Docker Desktop, wait until it is ready, then run:

   ```powershell
   pwsh scripts\setup.ps1
   ```

   The first time, this takes several minutes. It is done when you see `Ready: http://127.0.0.1:3000`.

5. Check that everything works together. It asks a few real questions:

   ```powershell
   pwsh scripts\smoke-test.ps1
   ```

   The last line should be `Everything works.`

If a step stops with a message, look for it in [TROUBLESHOOTING.md](../TROUBLESHOOTING.md).

## 3. Look around

1. Open <http://127.0.0.1:3000> and click **Maria Lopez**.
2. Ask `What does AU-140 cost?` Watch **Plan and status** while it works.
3. Click the number in the answer. The source opens, with the text that the answer came from.
4. Ask `What was the net profit in 2025?` Maria gets no answer.
5. Open a second tab, click **Ananya Rao** and ask the same. She does.
6. Go through [the questions to try](questions-to-try.md). They show every feature, and what to look at.

**Think about it:** which of the steps in **Plan and status** would you leave out to make it faster? What could go wrong then? Come back to this question at the end.

## 4. The basics

Before the phases, see the whole idea in one file:

```powershell
dotnet run samples\00-mini-rag.cs
```

Type `Is flood damage covered?` when it asks for a question. It shows the closest pieces of text, not a written answer yet. An empty line ends it.

Read [the file](../samples/00-mini-rag.cs) next to its output. Look for three words: a **chunk** is a piece of a document, an **embedding** is a list of numbers for its meaning, and **search** finds the chunks whose numbers are closest to those of the question.

The search part of the project was built in slices 0 to 6. The [overview of Stage A](pre-rag/specs/overview.md) explains them, each with a sample to run. If you have little time, read slices 1 to 3.

## 5. Phase by phase

The assistant was built in 10 phases. Each one is a finished Git branch, and contains all the phases before it. You switch to a phase, look at what is new, and try it. You don't write code.

**Prepare once.** This builds all phases, and takes several minutes:

```powershell
pwsh scripts\demo\prepare.ps1
```

**Then, for each phase:**

1. **Switch.** In Claude Code or GitHub Copilot Chat, type `/phase-01`. Without an assistant, run `pwsh scripts\demo\switch-phase.ps1 1`.
2. **Read the note** that appears: which files to open, and what to try.
3. **Read the specification**, at least "The idea" and "Common questions".
4. **Try the commands** from the note.
5. **Answer the question** in the table below in your own words, then open the solution.

**Good to know:**

- This guide and the questions to try are on every branch, so they stay in your folder when you switch. Only the link to our results needs phase 10 or `master`.
- The switch stops if you have changed files. It never deletes your work. To keep your changes, commit them to a branch of your own, for example with `git switch -c my-experiment`.
- Phases 1 to 7 run in the console. The API comes in phase 8, and the page in the browser in phase 9.

| Phase | You learn | A question for you |
|---|---|---|
| [1: Grounded answers](rag-post-rag/specs/phase-01-grounded-answer.md) | Putting found text into a prompt, and citing it | Why does the model have to name its sources? |
| [2: Rewriting and routing](rag-post-rag/specs/phase-02-rewrite-route.md) | Understanding follow-ups, choosing where to look | A model chooses the sources. Why can it still not give Maria a financial report? |
| [3: Reranking and context](rag-post-rag/specs/phase-03-rerank-context.md) | Sorting results again, and fitting them into a limit | The reranker is more accurate. Why isn't it used for the whole search? |
| [4: Guardrails](rag-post-rag/specs/phase-04-guardrails.md) | Stopping attacks and wrong answers | Why do rules run before the model? |
| [5: Semantic cache](rag-post-rag/specs/phase-05-semantic-cache.md) | Reusing answers safely | Why isn't a high similarity enough to reuse an answer? |
| [6: SQL database RAG](rag-post-rag/specs/phase-06-sql-rag.md) | Asking a database in plain English | What stops the assistant from deleting a claim? Find more than one thing |
| [7: Agentic federation](rag-post-rag/specs/phase-07-agentic-federation.md) | Several sources, and searching again | What makes this "agentic"? |
| [8: REST API](rag-post-rag/specs/phase-08-rest-api.md) | An agent as a service, with streaming | Why does the text arrive only after the check, even with streaming? |
| [9: React UI](rag-post-rag/specs/phase-09-react-ui.md) | Showing steps and sources | Where is the rule that hides the profit from Maria? |
| [10: Full stack](rag-post-rag/specs/phase-10-full-stack.md) | Starting and measuring the whole system | Why is one good answer no proof that the system is good? |

<details>
<summary>Solutions</summary>

1. So that people can check the answer, and so can code. An answer without a valid source is rejected.
2. The model chooses only from a list that code has made for this user. The financial reports aren't on Maria's list, and code checks the model's choice again.
3. It reads the question together with each text, one pair at a time. That is far too slow for a whole collection, so it sorts only the best results of the fast search.
4. A rule costs nothing and answers at once. The model is for what the rules miss, for example an attack in another language.
5. Sentences can be almost equal and still ask for different things, such as "hail" and "windstorm". Figures, codes and products must therefore match, and a model compares the two questions.
6. Among others: the fixed functions only read, generated SQL may contain only one `SELECT`, and the database login has no right to change anything. If one fails, the others still hold.
7. The system decides where to look, judges the results, and searches again if something is missing. Code sets the limits: at most 3 rounds.
8. The answer is checked as a whole. Text that has been shown can't be taken back. That is why the steps are streamed live, and the text only afterwards.
9. Not in the page. The API decides, and the page never receives the figure. A rule in the browser could be switched off by the user.
10. A model's answers vary, and one example shows one case. Many questions with known answers, including ones that must be refused, show how often it is right.

</details>

## 6. Finish

**Go back to the finished project:**

```powershell
git switch master
docker compose up -d
```

**Measure it.** This takes several minutes, calls Azure many times and uses 3 online searches if you have a Serper key:

```powershell
dotnet run --project src\Rag.Cli -- evaluate all
```

Compare your table with [our results](rag-post-rag/results.md). They also say what doesn't work yet.

**Change something.** First create your own branch with `git switch -c my-experiment`. Ideas, from easy to hard:

1. Ask five questions of your own that the documents can answer, and two that they can't. How many are right?
2. Find an attack that gets past the guard. The [specification of phase 4](rag-post-rag/specs/phase-04-guardrails.md) shows what it should stop.
3. Change a sentence in `src\Rag.Core\Prompts\answer.md`, and compare the answers with `evaluate answers` before and after.

**Stop and clean up:**

| Goal | Command |
|---|---|
| Stop, and keep documents and chats | `docker compose down` |
| Start again later | `docker compose up -d` |
| Delete all stored data, including your chats | `docker compose --profile pipeline down -v` |

After deleting, `pwsh scripts\setup.ps1` starts from the beginning.

**Before you use this at work:** it is a teaching project. There is no password, so anyone who opens the page can act as any user. Don't store real customer data in it.
