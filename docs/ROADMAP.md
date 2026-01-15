# C# Port Roadmap: PyMuPdf4LLM.NET

This document outlines the roadmap for porting pymupdf4llm-C from C to C# using MuPDF.NET, following a Test-Driven Development (TDD) approach.

## Overview

Port the pymupdf4llm-C library from C to C# using MuPDF.NET. The C# library will extract structured content from PDFs (text, tables, headings, lists) with styling information and output JSON compatible with the existing Python package.

## Project Structure

```
PyMuPdf4LLM.NET/
├── src/
│   └── PyMuPdf4LLM.Core/              # netstandard2.1 class library
│       ├── Models/                     # Data structures (Block, Span, Table, List, etc.)
│       ├── FontMetrics/                # Font analysis (histogram, median calculation)
│       ├── Classification/             # Block type detection (heading, code, list)
│       ├── Tables/                     # Edge-based table detection
│       ├── Lists/                      # List consolidation & indentation
│       ├── TextProcessing/             # Span building, style detection
│       ├── Extraction/                 # Page extraction pipeline
│       ├── Serialization/              # JSON output
│       └── PdfExtractor.cs            # Public API
│
└── tests/
    └── PyMuPdf4LLM.Core.Tests/        # xUnit test project
        ├── TestData/                   # Sample PDFs
        ├── Unit/                       # Algorithm tests
        ├── Integration/                # End-to-end tests
        └── Fixtures/                   # Test helpers
```

## Dependencies

- **MuPDF.NET** (v1.24.0+) - PDF processing with structured text extraction
- **System.Text.Json** (v8.0+) - JSON serialization
- **NUnit** + **NSubstitute** - Testing

## Implementation Phases

### Phase 1: Foundation
**TDD: Write tests first, then implement**

#### Models & Data Structures
- `BBox` (struct): Bounding box with intersection/union operations
- `TextStyle` (struct): Style flags (bold, italic, monospace, etc.)
- `TextSpan`: Styled text with font size and bbox
- `Block`: Container with type, spans, optional table/list data
- `BlockType` (enum): Paragraph, Heading, Table, List, Code, etc.

**Tests:** Equality, validation, immutability

#### Text Processing Basics
- `TextNormalizer`: Whitespace/newline normalization
- `UnicodeHelper`: Rune operations, bullet detection (including private use chars U+F0B7 → U+2022)

**Tests:** Unicode preservation, bullet character detection

#### Font Metrics
- `FontStats`: Histogram with 512 buckets for font size tracking
- `PageMetrics`: Mode (most frequent) and median font size calculation
- Heading threshold: `median * 1.25`

**Tests:** Mode/median calculation, empty data handling

### Phase 2: Classification Algorithms

#### Heading Detection
**Heuristics:**
- Font size >= 1.25x median AND length <= 160 chars
- Bold ratio >= 0.35
- All-caps detection
- Numeric prefix (1.2, I.A., etc.)
- Keywords ("Chapter", "Section", "Appendix")
- Level assignment: >=18pt → L1, >=14pt → L2, >=12pt → L3, else L4

**Tests:** Each heuristic independently, edge cases

#### List Detection
- Bullet patterns: •, -, *, ◦, ▪, →, private use chars
- Numbered patterns: "1.", "a.", "i.", "(1)", etc.
- Indent calculation: `(x0 - base_x) / (font_size * 2)`, clamped [0-6]

**Tests:** Pattern matching, false positives (e.g., "3.14" is not a list)

#### Code Block Detection
- Monospace ratio >= 0.8 with >= 2 lines

**Tests:** Ratio thresholds, single-line exclusion

### Phase 3: Table Detection
**Most complex subsystem - test incrementally**

#### Edge Detection & Merging
- Extract H/V edges from stroke paths (min length 3pt, max width 3pt)
- Snap tolerance: ~5% page width
- Join tolerance: ~2% page width
- Merge overlapping edges

**Tests:** Edge extraction, snapping, joining with synthetic data

#### Intersection & Cell Building
- Spatial hash for fast H/V intersection lookup
- Find grid intersections (tolerance: 1pt)
- Build cell grid from intersections
- Validate cell dimensions (min/max constraints)

**Tests:** Hash collisions, intersection finding, cell validation

#### Table Assembly
- Require >= 3 horizontal AND >= 3 vertical edges
- Extract text into cells using bounding boxes
- Group cells into rows

**Tests:** Full pipeline with known edge/cell configurations

### Phase 4: Text Span Building

#### Style Detection
- Bold/italic/monospace from MuPDF font flags
- Superscript: `char_y0 < line_y0 - threshold`
- Subscript: `char_y1 > line_y1 + threshold`
- Footnote reference detection (small digit after regular text)

**Tests:** Position-based detection, boundary cases

#### Span Building
- Split spans on style change
- Split spans on font size change (> 0.5pt delta)
- Calculate span bounding boxes
- Associate links from page links

**Tests:** Style transitions, font size changes, link association

### Phase 5: List Processing

#### List Consolidation
- Merge consecutive BLOCK_LIST items
- Vertical gap threshold: 2.5x font_size (min 20pt)
- Handle multi-line items (preserve newlines within items)
- Extract prefixes ("1.", "a)", etc.)
- Calculate indentation levels

**Tests:** Consecutive item merging, gap threshold, indent levels

### Phase 6: Page Extraction Pipeline

#### Block Builder
- Split blocks on bullet vs non-bullet
- Aggregate font metrics (bold/italic/mono ratios)
- Count lines
- Extract links

**Tests:** Block splitting rules, metric aggregation

#### Column Detection
- Occupancy bitmap (1000 bins across width)
- Detect gaps (>20pt) for column boundaries
- Assign blocks to columns

**Tests:** Single/multi-column layouts

#### Page Extractor (Main Pipeline)
1. Get MuPDF structured text page
2. Compute font metrics (histogram → median)
3. Detect tables (edge-based)
4. Build text blocks with spans
5. Classify blocks (heading, list, code, etc.)
6. Consolidate lists
7. Filter margin content (8% page bounds)
8. Sort blocks (column → y → x)

**Tests:** Full pipeline with simple PDFs, margin filtering

### Phase 7: Serialization & Output Formats

#### JSON Serialization
```json
[
  {
    "page": 0,
    "data": [
      {
        "type": "heading",
        "bbox": [72.03, 132.66, 542.7, 352.22],
        "length": 25,
        "level": 1,
        "spans": [
          {
            "text": "...",
            "font_size": 12.0,
            "bold": false,
            "italic": false,
            "monospace": false,
            "strikeout": false,
            "superscript": false,
            "subscript": false,
            "link": false,
            "uri": false
          }
        ]
      }
    ]
  }
]
```

**Key points:**
- Bounding boxes: 2 decimal places
- Boolean flags always present (not omitted)
- `uri` is `false` (not `null`) when no URI
- List items have `list_type`, `indent`, `prefix`
- Tables have `rows[]` with `cells[]`

**Tests:** JSON schema validation, all block types

#### Markdown Generation
Convert structured block data to clean, readable markdown:

**Conversion rules:**
- Headings: `#`, `##`, `###`, etc. based on level
- Paragraphs: Plain text with preserved line breaks
- Lists: Convert to markdown bullets (unordered) or numbered lists (ordered)
  - Preserve indentation levels with nested lists
  - Handle both bullet and numbered list types
- Tables: Convert to markdown table format with pipes (`|`)
  - Preserve cell content and alignment
- Code blocks: Wrap monospace content in triple backticks with language hints if available
- Inline styles: Preserve bold (**text**), italic (*text*), monospace (`code`)
- Links: Convert to markdown link format [text](url)
- Superscript/Subscript: Use Unicode or footnote-style notation

**Tests:** Markdown generation for all block types, style preservation, table rendering

#### Integration Tests
- Sample PDFs in `tests/TestData/`:
  - `simple_text.pdf` - Plain paragraphs
  - `with_headings.pdf` - Heading levels 1-4
  - `with_tables.pdf` - Grid tables
  - `with_lists.pdf` - Bulleted & numbered lists
  - `complex_document.pdf` - All features
- Compare against golden JSON outputs
- Test cross-platform (Windows/Linux/macOS)

### Phase 8: Parallelization & API

#### Parallel Processing
Replace `fork()` with Task-based parallelism:
```csharp
await Parallel.ForEachAsync(
    Enumerable.Range(0, pageCount),
    new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount },
    async (pageIndex, ct) => {
        results[pageIndex] = await extractor.ExtractPageAsync(doc, pageIndex, ct);
    });
```

**Tests:** Thread safety, cancellation, resource disposal

#### Public API
```csharp
public sealed class PdfExtractor
{
    // Extract to JSON file
    Task<string> ExtractToJsonAsync(
        string pdfPath,
        string? outputPath = null,
        CancellationToken cancellationToken = default);

    // Extract to Markdown file
    Task<string> ExtractToMarkdownAsync(
        string pdfPath,
        string? outputPath = null,
        CancellationToken cancellationToken = default);

    // Streaming API: Process pages one at a time (memory-efficient)
    IAsyncEnumerable<IReadOnlyList<Block>> ExtractPagesAsync(
        string pdfPath,
        CancellationToken cancellationToken = default);

    // Convert block data to markdown string
    string BlocksToMarkdown(IEnumerable<Block> blocks);
}
```

**Tests:** File I/O, error handling (invalid PDF, missing file), streaming behavior, markdown output formatting

## Key Algorithms & Thresholds

| Component | Threshold | Purpose |
|-----------|-----------|---------|
| Heading detection | font_size >= 1.25x median | Primary heading indicator |
| Heading text length | <= 160 chars | Constrain heading candidates |
| Heading bold ratio | >= 0.35 | Secondary heading indicator |
| Code block mono ratio | >= 0.8 with >= 2 lines | Code block detection |
| Span font size delta | > 0.5pt | Split spans on size change |
| List vertical gap | 2.5x font_size (min 20pt) | Item grouping threshold |
| List indent unit | font_size * 2 | Indentation level calculation |
| Table edge min length | 3pt | Valid edge requirement |
| Table edge max width | 3pt | Line thickness filter |
| Table min edges | >= 3H and >= 3V | Minimum grid requirement |
| Table snap tolerance | ~5% page width | Edge alignment |
| Table join tolerance | ~2% page width | Edge connection |
| Margin area | 8% page bounds | Content exclusion zone |

## MuPDF.NET API Usage

```csharp
// C code:
// fz_stext_page* stext = fz_new_stext_page_from_page(ctx, page, &opts);
// for (fz_stext_block* block = stext->first_block; block; block = block->next)

// C# equivalent:
using var doc = new MuPdfDocument(pdfPath);
var page = doc.LoadPage(pageNumber);
var textPage = page.ToStructuredText();

foreach (var block in textPage.Blocks)
{
    if (block.Type == BlockType.Text)
    {
        foreach (var line in block.Lines)
        {
            foreach (var character in line.Characters)
            {
                // Access: character.C (rune), character.Font, character.Size
                // Get bold: character.Font?.IsBold ?? false
                // Get bbox: character.Quad or character.BoundingBox
            }
        }
    }
}
```

## Critical Files to Reference

These files in the current C implementation contain the algorithms to port:

1. **src/page_extractor.c** (lines 24-487) - Main extraction pipeline and classification logic
2. **include/block_info.h** (lines 1-100) - All data structures
3. **src/table/table_core.c** - Edge-based table detection algorithm
4. **src/list.c** (lines 144-403) - List consolidation
5. **src/serialize.c** - Exact JSON format specification
6. **pymupdf4llm_c/models.py** - Python Pydantic models for compatibility

## Test Coverage Goals

- **Unit tests:** 80%+ code coverage
- **Critical algorithms:** 100% branch coverage (classification, table detection, list consolidation)
- **Integration tests:** All major code paths with real PDFs

## Performance Targets

- Within 30% of C version speed (stretch: within 10%)
- Benchmark against ~300 pages/second baseline

## Success Criteria

1. All unit tests passing (80%+ coverage)
2. Integration tests with sample PDFs passing
3. JSON and Markdown output correctly formatted
4. Markdown preserves document structure and styling (headings, lists, tables, links)
5. Cross-platform (Windows, Linux, macOS via CI)
6. Performance within 30% of C version

## Verification Steps

### Unit Test Verification
```bash
dotnet test --filter "Category=Unit" --collect:"XPlat Code Coverage"
# Verify: 80%+ coverage
```

### Integration Test Verification
```bash
# Extract test PDFs to JSON
dotnet run --project src/PyMuPdf4LLM.Cli -- tests/TestData/simple_text.pdf output.json

# Extract test PDFs to Markdown
dotnet run --project src/PyMuPdf4LLM.Cli -- --format markdown tests/TestData/simple_text.pdf output.md

# Compare against golden outputs
diff output.json tests/TestData/golden/simple_text.json
diff output.md tests/TestData/golden/simple_text.md
```

### Markdown Output Verification
```bash
# Verify markdown structure and readability
- Headings properly formatted with # symbols
- Lists indentation preserved
- Tables rendered with pipe delimiters
- Inline styles (bold, italic, code) preserved
- Links converted to markdown format [text](url)
- Overall document layout matches PDF structure
```

### Cross-Platform Verification
CI pipeline tests on: `ubuntu-latest`, `windows-latest`, `macos-latest`

### Performance Verification
```bash
dotnet run --project tests/PyMuPdf4LLM.Benchmarks -c Release
# Target: < 5 seconds for 100-page PDF on modern CPU
```

## Risk Mitigation

| Risk | Mitigation |
|------|-----------|
| MuPDF.NET API differences | Abstract with `IMuPdfWrapper` interface |
| Performance regression | Benchmark on every PR, establish baseline |
| Markdown formatting issues | Comprehensive tests for all block types, visual review of output |
| JSON serialization bugs | Schema validation tests, unit tests for all field types |
| Edge case bugs | Port C logic exactly, comprehensive edge case tests |

## CI/CD Pipeline

```yaml
# .github/workflows/ci.yml
on: [push, pull_request]
jobs:
  test:
    matrix:
      os: [ubuntu-latest, windows-latest, macos-latest]
    steps:
      - Checkout
      - Setup .NET 8.0
      - Restore dependencies
      - Build
      - Test with coverage
      - Upload to Codecov
```

## Getting Started

1. Create GitHub repository: `PyMuPdf4LLM.NET`
2. Initialize solution with test project
3. Configure CI/CD pipeline
4. Begin Phase 1: Foundation (Models + Text Processing)
5. Follow TDD cycle: Red (failing test) → Green (implementation) → Refactor
