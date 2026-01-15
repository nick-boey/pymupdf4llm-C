# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

PyMuPDF4LLM-C is a high-performance PDF-to-JSON extractor written in C with Python bindings. It extracts structured content from PDFs (text, tables, headings, lists) with bounding boxes, font metrics, and styling information. Performance: ~300 pages/second.

## Build Commands

### Prerequisites
MuPDF shared library required in `lib/mupdf/`:
- Build from submodule: `cd mupdf && make shared=yes release=yes lib`
- Or download precompiled v1.27.0 from URLs in BUILD.md

### Build C Library
```bash
mkdir build && cd build
cmake .. -DMUPDF_LIB_DIR=../lib/mupdf
make
```

### Install Python Package
```bash
pip install .                    # Standard install
pip install -e .                 # Editable install for development
pip install ".[dev]"             # With dev dependencies (pytest, ruff)
```

### Lint and Format
```bash
ruff check pymupdf4llm_c/        # Lint Python
ruff format pymupdf4llm_c/       # Format Python
ruff check --fix pymupdf4llm_c/  # Auto-fix lint issues
```

### Run Tests
```bash
pytest                           # Run all tests
pytest tests/test_foo.py         # Single test file
pytest -k "test_name"            # Single test by name
pytest -m unit                   # Run by marker (unit, integration, slow, smoke)
```

## Architecture

### Data Flow
```
PDF → to_json() [Python] → pdf_to_json() [C/CFFI] → extract_page_blocks()
    → [MuPDF text analysis, table/list detection, block classification]
    → serialize to JSON → ConversionResult → .collect() or iterate
```

### C Core (`src/`)
- `to_md.c` - Entry point, merges per-page JSON into single output
- `page_extractor.c` - Main extraction logic using MuPDF's stext_page
- `table/` - Table detection (grid-based, edge detection, cell capture)
- `serialize.c` - JSON serialization
- `block_info.c` - Block classification (heading/paragraph/table/list)
- `font_metrics.c`, `text_utils.c`, `list.c` - Supporting modules

### Python Package (`pymupdf4llm_c/`)
- `api.py` - Public `to_json()` function, ConversionResult class
- `models.py` - Pydantic models: Block, Page, Pages with cached markdown
- `_cffi.py` - CFFI bindings to C library
- `_lib.py` - Shared library discovery (checks `PYMUPDF4LLM_C_LIB` env var)
- `_block_converter.py` - Block dict to markdown conversion

### Block Types
Text blocks have: `type`, `bbox`, `font_size`, `spans[]` (with bold/italic/monospace/etc.)
Tables add: `rows[]` with `cells[]`
Headings add: `level` (1-6)
Lists add: `items[]` with `list_type`, `indent`, `prefix`

## Code Patterns

### C Conventions
- Dynamic arrays (`BlockArray`, `EdgeArray`) with init/push/free pattern
- Functions return 0 on success, -1 on error
- Manual memory management with explicit free functions

### Python Conventions
- Pydantic models with `@cached_property` for lazy markdown conversion
- Library path override via `PYMUPDF4LLM_C_LIB` environment variable
- Ruff linting: E, F, W, C, D, N, T, B rules; max complexity 8; Google docstrings

## Quick Development Cycle
1. Modify C code in `src/` or `include/`
2. Rebuild: `cmake --build build --target tomd`
3. Test: `pytest` or use CLI: `python -m pymupdf4llm_c.main input.pdf`
