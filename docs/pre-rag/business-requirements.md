# Business requirements: Stage A (Pre-RAG)

**Status:** agreed 2026-12-28

## Purpose

Business users in an insurance organisation need answers drawn from company documents: US policies, EU policies and restricted financial reports. The full system will be an AI assistant that answers their questions.

Stage A prepares the data: it turns PDFs into content that can be searched safely. Stage B will use that content to write answers.

## Users

| User | Needs |
|---|---|
| US business user | Find information in US policy documents |
| EU business user | Find information in EU policy documents |
| Executive | Find information in all documents, including financial reports |

## Requirements

| ID | Requirement | Slice |
|---|---|---|
| BR-01 | Users can search policy documents and financial reports with a question in plain English | 1 for the first policy, all documents by 5 |
| BR-02 | Users can find a document by its meaning, by exact words, or by both together | 2 |
| BR-03 | Only executives can see financial reports | 3 |
| BR-04 | US business users see only US policies, and EU business users see only EU policies | 3 |
| BR-05 | Executives can see all documents | 3 |
| BR-06 | Figures inside tables can be found and keep their row and column meaning | 4 |
| BR-07 | Scanned documents can be searched | 5 |
| BR-08 | New and changed documents become searchable without manual work | 6 |
| BR-09 | Removed or replaced documents stop appearing in results, but are kept until someone purges them | 6 |
| BR-10 | Each search result shows which document and page it came from | 1 |
| BR-11 | Users can narrow a search to one insurance product or document category | 3 |

## Access rules

| User | Financial reports | US policies | EU policies |
|---|---|---|---|
| US business user | No | Yes | No |
| EU business user | No | No | Yes |
| Executive | Yes | Yes | Yes |

## Scope

| In scope | Out of scope |
|---|---|
| Insurance documents in English | Other BFSI areas and languages |
| 10 synthetic sample PDFs | Real customer or company data |
| Running on one machine | Azure hosting |
| Simulated users | Real sign-in |
| Search results | Written answers from an AI assistant (Stage B) |
