# Non-functional requirements: Stage A (Pre-RAG)

**Status:** agreed 2026-12-28. These are targets for a PoC on one machine. They were measured in slice 6, and access control is also tested from slice 3.

## Targets

| ID | Area | Target | How it is checked |
|---|---|---|---|
| NFR-01 | Security | No restricted result for any test user | Every test question is run as every simulated user |
| NFR-02 | Search quality | The right chunk is in the top 5 for at least 90% of about 30 test questions | Test questions with known answers |
| NFR-03 | Speed | 95% of searches finish within 2 seconds, including the call to Azure | Timed during the same test |
| NFR-04 | Reliability | Running the pipeline again creates no duplicates | Point counts compared before and after |
| NFR-05 | Data protection | Synthetic data only | Review of the sample documents |

Measured on 2026-12-28 with `evaluate`:

| ID | Result |
|---|---|
| NFR-01 | Met. No restricted result among 1,326 results from 315 searches |
| NFR-02 | Met, but only just. Hybrid search found 27 of 30, which is exactly 90% |
| NFR-03 | Met. 95% of searches finished within 0.35 seconds |
| NFR-04 | Met. A second run changed nothing and called Azure 0 times |
| NFR-05 | Met. All 10 documents are synthetic |

## Rules

| ID | Area | Rule |
|---|---|---|
| NFR-10 | Secrets | Keys are kept in `.env` only and never appear in Git, logs or images |
| NFR-11 | Network | Qdrant accepts connections from the local machine only |
| NFR-12 | Failures | One bad file never stops a run |
| NFR-13 | Monitoring | Structured console logs and a summary for each run |
| NFR-14 | Licensing | Free, permissive licences only, unless agreed otherwise |
| NFR-15 | Cost | LLM text is cached, and unchanged files are not embedded again |

## Needed before production

Not part of this PoC. Targets still have to be agreed.

| Area | What would change |
|---|---|
| Identity | Microsoft Entra ID sign-in instead of simulated users, and no API keys |
| Access control | Qdrant tokens limited to each collection, as a second barrier behind the application |
| Data residency | Decide whether EU documents must be stored and processed in the EU |
| Availability | High availability, backups and recovery targets |
| Audit | A record of who searched for what |
| Monitoring | Central traces, metrics and alerts |
