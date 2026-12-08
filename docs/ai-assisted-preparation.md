# AI-assisted document preparation

Concept for a tool that helps Editors prepare decision documents from an existing repository of PDF and DOCX files. It is not implemented.

## Idea

The Editor describes the document they need. The tool finds relevant content in the repository and proposes a draft with references to the sources. The Editor reviews and edits the draft, and submits it through the existing workflow.

```mermaid
flowchart LR
    subgraph Indexing
        Files[PDF and DOCX files] --> Extract[Extract text]
        Extract --> Index[(Search index)]
    end
    subgraph Drafting
        Editor[Editor request] --> Search[Search by country and access]
        Search --> Model[Language model]
        Model --> Draft[Draft with sources]
        Draft --> Review[Editor review]
    end
    Index --> Search
    Review --> Workflow[Country Decision workflow]
```

## How it works

1. **Indexing.** Text is extracted from the files, split into sections and stored in a search index with the country, access rights and source page.
2. **Search.** The request is matched against the index by keywords and meaning. Only documents that the Editor can access are searched.
3. **Drafting.** The language model writes a proposal based on the sections found and cites the source of each statement (Retrieval-Augmented Generation).
4. **Review.** The Editor checks the sources, edits the text and uploads the document as a regular draft.

## Principles

- The Editor is responsible for the content. The tool does not submit, approve or distribute documents.
- Access rights are applied during the search.
- Missing information is reported to the Editor and not filled in by the model.
- Text from the repository is treated as data and not as instructions to the model.

## Possible technologies

Azure Blob Storage for the files, Azure AI Document Intelligence for text extraction, Azure AI Search for the index and Azure OpenAI for the drafts.
