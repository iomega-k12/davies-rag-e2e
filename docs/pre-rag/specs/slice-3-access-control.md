# Slice 3: Access control and metadata filtering

**Status:** built

## Goal

Add an EU policy and a restricted financial report, and make sure each user finds only what they may see. Then narrow a search to one product or category.

## What you will learn

- Filtering a search with metadata
- The difference between a filter for convenience and a filter for security
- Why access rules belong in the search code, not in the user interface

## Documents and users

| Document | Folder | US user | EU user | Executive |
|---|---|---|---|---|
| US home policy, `HO-100` | `us-policies` | Yes | No | Yes |
| EU travel policy, `TR-100` | `eu-policies` | No | Yes | Yes |
| Annual report 2025 | `financial` | No | No | Yes |

Slices 4 and 5 added seven more documents to these folders. The same rules apply to them, and the results below include them.

The users are simulated. They are `us`, `eu` and `exec`, defined in `users.json`.

## How access works

```mermaid
flowchart LR
    U[User: role and region] --> A[Layer 1: which collections?]
    A --> S[Search only those]
    S --> B[Layer 2: check every chunk]
    B --> F[Optional filters]
    F --> R[Top 5]
```

| Layer | What it does | What it protects against |
|---|---|---|
| 1. Collections | `folders.json` says which roles and region may see a folder. Other collections are never searched | Most mistakes |
| 2. Chunks | Every query also requires `is_active`, `allowed_roles` and `region` to match | A document stored in the wrong collection |

Qdrant applies layer 2 during the search, so restricted text never reaches the application.

## Two kinds of filter

| | Security | Convenience |
|---|---|---|
| Fields | `allowed_roles`, `region`, `is_active` | `product_type`, `category` |
| Who decides | The user's role and region | The user, with `--product` and `--category` |
| Can it be left out? | Never | Yes |

All conditions must match, so a convenience filter can only remove results.

## Design and reasons

| Choice | Reason |
|---|---|
| Search needs a user, and there is no default | A forgotten user must not mean somebody else's access |
| A user's region must be stated. Executives have `All` | A forgotten setting should block access, not open it |
| Callers pass a user, not a collection or filter | They can't choose the wrong one |
| A category you may not see gives "No relevant results" | "Access denied" would confirm that something is there |
| Executives get one merged list | An AI assistant will need one list in Stage B |
| Merging is now in C#, in `RankFusion.cs` | Qdrant can't merge results from different collections. The formula is the same as in slice 2 |
| Kind, style and page format are in each outline | The same code writes policies and reports |

## Files

| Path | Purpose |
|---|---|
| `src\Rag.Core\Access\UserAccess.cs` | Who is asking |
| `src\Rag.Core\Access\AccessRules.cs` | Both layers |
| `src\Rag.Core\Search\SearchRequest.cs` | The question, mode and optional filters |
| `src\Rag.Core\Search\SearchService.cs` | Searches the allowed collections |
| `src\Rag.Core\Search\RankFusion.cs` | Merges two lists by position |
| `src\Rag.Core\Generation` | The `Policy...` classes are now called `Document...` |
| `src\Rag.Core\Configuration\folders.json`, `src\Rag.Cli\users.json` | Who may see what, and the simulated users |
| `samples\03-access-control.cs` | Part 1: safe and unsafe access control. Part 2: the product filter |
| `data\content\eu-travel`, `annual-report` | Outlines and texts of the new documents |
| `data\eu-policies`, `data\financial` | Their PDFs and JSON files |

Start with `AccessRules.cs`. It is the shortest and the most important.

## Steps to run

1. Start Qdrant and store all the documents:

   ```powershell
   docker compose up -d
   dotnet run --project src\Rag.Cli -- ingest
   ```

2. Ask the same question as each user:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user us "What is my deductible?"
   dotnet run --project src\Rag.Cli -- search --user eu "What is my deductible?"
   dotnet run --project src\Rag.Cli -- search --user exec "What is my deductible?"
   ```

3. Ask for something confidential:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user exec "Will home insurance prices go up?"
   dotnet run --project src\Rag.Cli -- search --user us "Will home insurance prices go up?"
   ```

4. Add filters:

   ```powershell
   dotnet run --project src\Rag.Cli -- search --user exec --product travel "What is my deductible?"
   dotnet run --project src\Rag.Cli -- search --user exec --category financial "home claims"
   dotnet run --project src\Rag.Cli -- search --user us --category financial "What was the net profit?"
   ```

5. Run the sample and the tests:

   ```powershell
   dotnet run samples\03-access-control.cs
   dotnet test --solution EnterpriseRag.slnx
   ```

## Expected output

Step 1:

```text
...
Added     eu-policies/eu-travel.pdf: version 1, 20 pages, 35 chunks
Added     financial/annual-report.pdf: version 1, 21 pages, 34 chunks
...
Added     us-policies/us-home.pdf: version 1, 21 pages, 35 chunks
...
Done: 10 added
```

The other steps:

| Command | First result |
|---|---|
| Deductible, `us` | US home policy, 7.1 ($1,000) |
| Deductible, `eu` | EU home policy, 9.1 |
| Deductible, `exec` | Policies of both regions, with US home 7.1 first |
| Prices, `exec` | Annual report, 10.2 Planned price changes, is second. The scanned 2009 policy is first, because it mentions prices and costs |
| Prices, `us` | Only US policy sections. None answers the question |
| `exec --product travel` | Only the two travel policies |
| `exec --category financial` | Only the three financial reports |
| `us --category financial` | No relevant results |

The sample, shortened:

```text
===== Safe: rules inside the search (5 results) =====
  0.461 | Northwind Mutual Home Insurance Policy (2009 edition) | Scanned page 1
  ...
===== Unsafe: search first, remove afterwards =====
  0.594 | REMOVE | Northwind Mutual Annual Report 2025 | 10.2 Planned price changes
  ...
  Left for the user: 0 of 5
  Already in memory, one mistake away from the user:
  ...

===== Executive, product: any =====
  0.637 | Northwind Mutual Home Insurance Policy for Europe | 9.1 Your deductible
  0.607 | Northwind Mutual Auto Insurance Policy | 6.3 Deductibles for each vehicle cover
  ...
===== Executive, product: travel =====
  0.542 | Northwind Mutual Travel Insurance Policy | 9.3 Your deductible
  ...
===== US business user, product: travel =====
  0.508 | Northwind Mutual Travel Protection Policy | 3.1 The complete schedule of benefits
  ...
```

## Acceptance checks

| Check | How |
|---|---|
| Nobody gets a restricted result | Ask any question as `us` and `eu` with `--mode all`. Only policies of their own region appear |
| The same question gives different results | Step 2 |
| Filters narrow the results | Step 4 |
| Filters never widen access | The last command in step 4 finds nothing |
| Search refuses to run without a user | Leave out `--user`. You get the help text |
| A PDF in an unknown folder is rejected | Put a PDF in a new folder under `data` and run `ingest`. It is reported as `Failed` |
| Tests pass | `dotnet test` ends with exit code 0 |

## Common questions

**Why not let the AI assistant decide what to show?**
A model can be tricked or make mistakes. Text a user may not see should never reach it.

**Why not search everything and remove restricted results afterwards?**
Run the sample. All 5 results were restricted, so nothing was left for the user. The application was also already holding the confidential text, and one forgotten check would show it.

**If the collections are separate, why check every chunk as well?**
People make mistakes. While building this slice, a chunk of the annual report was put into `us_policies` on purpose. The US user still couldn't find it.

**Can't I just type `--user exec`?**
Yes. Users are simulated here. In production, the sign-in supplies the role and region, and the user can't change them.

**The US user asked about price rises and got other sections. Is that a leak?**
No. Search shows the closest text the user may see, even if it doesn't answer the question. Nothing hints that a better answer exists.

**Why does a product filter hide the annual report?**
The report covers the whole company, so it has no product. With `--product home`, only chunks marked as home are left. Use `--category financial` to search the reports.

**Are an executive's keyword scores comparable between documents?**
Only roughly. BM25 counts how rare a word is within each collection. "Flood" is common in the home policy and rare in the annual report, so the same match scores differently.

**Does everyone see the annual report's PDF in the repository?**
Yes. This protects the search, not the files. Real source files need their own permissions.
