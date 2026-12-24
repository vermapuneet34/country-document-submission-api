# AI-assisted drafting (design only, not implemented)

```mermaid
flowchart TD
    A["Repository: PDF / DOCX"] --> B["Extract text<br/>OCR if scanned"]
    B --> C["Chunk with source location"]
    C --> D[("Index tagged by country")]
    E(["Country Editor"]) --> F["Check role and country"]
    F --> G["Retrieve passages<br/>filtered by country"]
    D --> G
    G --> H["AI drafts with citations"]
    H --> I["Citation check"]
    I --> J["Editor reviews and edits"]
    J --> K["Editor uploads and submits"]
```

## Safety rules
- Filter by the Editor's country before searching.
- Check that every cited passage was actually retrieved. The Editor still verifies that it supports the claim.
- Report missing evidence instead of inventing it.
- Treat document text as data, not instructions.
- The AI cannot submit or approve.
- Log the requester, sources and model version.
- Use an approved model provider that doesn't train on submitted data.

## Trade-offs
- Retrieval keeps cost low but can miss relevant passages.
- Tables and complex layouts may extract poorly.

## Evaluation
Use fictional documents and test questions to check retrieval, citations, reported gaps and country isolation.