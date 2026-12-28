# 001: Stage A planning

**Date:** 2026-12-28 | **Outcome:** plan approved for slice 0. Each later slice needs its own go-ahead.

The client's name and website are redacted on request.

## Prompts

### 1. Initial brief

> My name is Ramkumar, who has been designing Enterprise Agentic RAG System design for a given business requirement on a BFSI domain. My client name is [redacted], but do NOT use this name anywhere in the document, this is for your reference purposes only.
>
> As an enterprise architect, you're going to help me to assisting designing and capturing
>
> - business requirement
> - technical requirements
> - non-functional requirements
>
> So all are documented.
>
> At a high level, I need to design a system which helps to build an Agentic AI assistant which provides KB(s) | Documents | Articles based QAs to my business users. Those documents are specific to US | EU specific customers, and some of them are financial reports accessible only by business executives, not anyone publicly.
>
> As per the requirements, I would like to have the following stages in the implementation.
>
> Stage A: Pre-RAG
>
> - data generation (sample PDF documents with simple, moderately complex table structured documents)
> - data engineering which prepares Vector Databases
> - various types of Chunking strategies
> - mainly using OpenAI compatible (Azure Hosted) models and embeddings
> - Qdrant vector database engine is preferred
> - needs to support various types of searches (similarity | semantic, keyword (BM25) and hybrid search)
> - Store them into multiple vector databases (financial documents, US policy documents, EU policy documents)
> - Capturing metadata including roles (who have access to those documents)
> - Containerized Data Engineering Pipeline
> - Containerized Vector Database Engine
>
> Stage B: RAG and Post-RAG
>
> We shall discuss this later once we are aligned in the pre-rag
>
> NOTES:
>
> - Do NOT assume anything on your own, you should always clarify with me whenever there's a chance
> - Do NOT generate any contents (scripts | sources | commands | files) unless I review | approve what we would like to design
> - Do NOT generate your responses as detail as possible, it should always be brief. If I ask you to detail, then only you should be detailing.
> - I prefer MCQs (multiple-choice-questions) based QAs so we both are aligned.
> - You should be documenting prompts with questions, decisions in docs\prompts folder
> - Whenever I choose a non-obvious option, you should be criticizing me, and explain why I should not be choosing the same. best alternative also should be highlighted.
> - I would like to experience the complete pipeline (pre-rag engineering) in a vertical sliced, so everything gets added at the end of the implementation. At every stage, i should be able to see a working condition of a simple | easy to understand application.
> - I have already created a project structure, which I would like to mainintain for my application, of course i am quite flexible in terms of adding more folders with my permissions.
>
> Do you understand my requirements? Let's go and proceed.

### 2. Follow-ups

| Prompt | Outcome |
|---|---|
| "what are all the configuration settings do you need from my end for Azure Open AI access, so I can keep them in .env file?" | Four settings, listed in `.env.example` |
| "totally how many slices are you planning to create?" | Seven, numbered 0 to 6 |
| "by end of slice 0, will I be able to run a sample console application that demonstrates the complete workflow" | It would not have, so a mini end-to-end demo was added to slice 0 |
| "can you generate the implementation specification as part of your plan and update docs folder appropriately, so my students would be able to clarify as and when they're implemented?" | Specifications added in `docs\pre-rag\specs` |
| "i need a practical and realistic PDF documents for all insurance policy documents, can you highlight the number of pages each documents would be having approximately?" | Page counts proposed for each PDF |
| "Good that we shall stick to moderate number of pages in documents and scanned 6 is good" | Clarified as about 20 pages for each text PDF |

## Questions and decisions

### Round 1: business scope and access

| Question | Decision |
|---|---|
| Target maturity | PoC / demo, runs locally |
| BFSI sub-domain | Insurance |
| Role model | Two roles: business user, executive |
| Is region an access boundary? | Yes, strict |
| What can executives access? | Financial reports, US policies and EU policies |
| Requirements format | Three files in `docs\pre-rag` |
| Housekeeping | Create `docs\prompts`, rename `TROUBLSHOOTING.md`, initialise Git |

### Round 2: data and platform

| Question | Decision |
|---|---|
| Two roles can't express a strict region boundary. How to fix it? | Keep two roles, add a region to each user |
| Complexity levels | Simple, plain tables, complex tables, scanned pages |
| Number of PDFs | 10: three categories x three levels, plus one scanned |
| PDF text | Written by an LLM, cached to limit cost, with a reset option |
| Table figures | Fixed data, so tests have known answers |
| Language | English only |
| Platform | .NET 10 with C# 14 |
| PDF parser | PdfPig and Tesseract OCR |
| PDF writer | MigraDoc |

### Round 3: parsing, chunking and search

| Question | Decision |
|---|---|
| MigraDoc licence | Pin 6.2.4, the last stable MIT release |
| Table extraction | PdfPig + Tabula + Tesseract, no Azure fallback |
| Vector database layout | One Qdrant server, three collections |
| Chunking | Policies by heading, financial reports table-aware, scans by fixed size with overlap |
| Embedding model | `text-embedding-3-small`, 1536 dimensions |
| BM25 | Qdrant full-text index with BM25 scoring |

### Round 4: pipeline and app

| Question | Decision |
|---|---|
| Collections, now that each document type has one strategy | Three only, with the strategy stored as metadata |
| Tables inside policy documents | Handled by the table-aware chunker |
| Category of the scanned PDF | US policy |
| Demo app | Console app, plus a container image that runs the pipeline on a schedule |
| Containers | Docker Compose |
| User identity | Simulated users |
| Azure authentication | API key in `.env` |
| Chat model | `gpt-5.4-mini` |

### Round 5: operations and structure

| Question | Decision |
|---|---|
| Scheduler | Built into the app |
| Frequency | Configurable, daily by default |
| What each run processes | Only new or changed files |
| Deleted files | Chunks are kept and marked inactive |
| Changed files | Old version marked inactive, new version added |
| Permanent removal | Manual purge command |
| One PDF fails | Log it, skip it, continue, report at the end |
| Monitoring | Structured console logs and a summary per run |
| Source of access metadata | The PDF's folder. Unknown folders are rejected |
| Solution structure | Shared library, console app and xUnit tests. Single-file demos in `samples` |
| PDF source content | `data\content` |
| NFR targets | Accepted as proposed |
| Slice order | Accepted as proposed |

### Specifications

| Question | Decision |
|---|---|
| Detail | Slice 0 in full, later slices as outlines until just before they are built |
| Layout | One overview and one file per slice |
| Audience | Students who know C# but are new to RAG |

### After slice 0

| Question | Decision |
|---|---|
| How long should the sample PDFs be? | About 20 pages for each of the 9 text PDFs, 6 pages for the scanned one |

## Choices that were challenged

| First choice | Concern | Result |
|---|---|---|
| Two roles with a strict region boundary | Roles alone can't separate US from EU users | Region added to each user |
| .NET 10 with C# 15 | C# 15 belongs to .NET 11 | .NET 10 with C# 14 |
| Extracting tables with PdfPig only | PdfPig reads words and positions. Tabula, built on it, rebuilds rows and columns | Tabula added |
| Separate collections per chunking strategy | Not needed once each document type had one strategy | Three collections |

## Found while building slice 0

| Finding | Action |
|---|---|
| MigraDoc 6.2.4 pulls in a version of `System.Security.Cryptography.Pkcs` with known vulnerabilities | Patched version set in `Directory.Packages.props` |
| xUnit v3 needs the newer .NET test runner | Enabled in `global.json` |
