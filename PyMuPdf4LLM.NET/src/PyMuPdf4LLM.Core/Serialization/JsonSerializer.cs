using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Serialization;

/// <summary>
/// JSON serialization for PDF extraction results.
/// </summary>
public static class BlockJsonSerializer
{
    private static readonly JsonSerializerOptions DefaultOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    /// <summary>
    /// Serializes blocks to JSON format matching the C library output.
    /// </summary>
    public static string SerializeBlocks(IReadOnlyList<Block> blocks)
    {
        var sb = new StringBuilder();
        sb.Append('[');

        bool first = true;
        foreach (var block in blocks)
        {
            if (!first) sb.Append(',');
            first = false;

            SerializeBlock(sb, block);
        }

        sb.Append(']');
        return sb.ToString();
    }

    /// <summary>
    /// Serializes a single page with page number.
    /// </summary>
    public static string SerializePage(int pageNumber, IReadOnlyList<Block> blocks)
    {
        var sb = new StringBuilder();
        sb.Append("{\"page\":");
        sb.Append(pageNumber);
        sb.Append(",\"data\":");
        sb.Append(SerializeBlocks(blocks));
        sb.Append('}');
        return sb.ToString();
    }

    /// <summary>
    /// Serializes multiple pages.
    /// </summary>
    public static string SerializePages(IReadOnlyList<(int PageNumber, IReadOnlyList<Block> Blocks)> pages)
    {
        var sb = new StringBuilder();
        sb.Append('[');

        bool first = true;
        foreach (var (pageNumber, blocks) in pages)
        {
            if (!first) sb.Append(',');
            first = false;

            sb.Append(SerializePage(pageNumber, blocks));
        }

        sb.Append(']');
        return sb.ToString();
    }

    private static void SerializeBlock(StringBuilder sb, Block block)
    {
        sb.Append('{');

        // Type
        sb.Append("\"type\":\"");
        sb.Append(block.Type.ToJsonString());
        sb.Append('"');

        // BBox (2 decimal places)
        sb.Append(",\"bbox\":[");
        sb.AppendFormat("{0:F2},{1:F2},{2:F2},{3:F2}",
            block.BBox.X0, block.BBox.Y0, block.BBox.X1, block.BBox.Y1);
        sb.Append(']');

        // Length
        sb.Append(",\"length\":");
        sb.Append(block.Length);

        // Type-specific fields
        if (block.Type == BlockType.Paragraph || block.Type == BlockType.Code)
        {
            sb.Append(",\"lines\":");
            sb.Append(block.Lines ?? 0);
        }

        if (block.Type == BlockType.Heading && block.Level.HasValue)
        {
            sb.Append(",\"level\":");
            sb.Append(block.Level.Value);
        }

        // Spans (always present)
        sb.Append(",\"spans\":");
        SerializeSpans(sb, block.Spans);

        // List items
        if (block.Type == BlockType.List)
        {
            sb.Append(",\"items\":");
            if (block.Items != null && block.Items.Count > 0)
            {
                SerializeListItems(sb, block.Items);
            }
            else
            {
                sb.Append("[]");
            }
        }

        // Table rows
        if (block.Type == BlockType.Table)
        {
            sb.AppendFormat(",\"row_count\":{0}", block.RowCount ?? 0);
            sb.AppendFormat(",\"col_count\":{0}", block.ColCount ?? 0);
            sb.AppendFormat(",\"cell_count\":{0}", block.CellCount ?? 0);

            sb.Append(",\"rows\":");
            if (block.Rows != null && block.Rows.Count > 0)
            {
                SerializeTableRows(sb, block.Rows);
            }
            else
            {
                sb.Append("[]");
            }
        }

        sb.Append('}');
    }

    private static void SerializeSpans(StringBuilder sb, IReadOnlyList<TextSpan> spans)
    {
        sb.Append('[');

        bool first = true;
        foreach (var span in spans)
        {
            string trimmed = span.Text.Trim();
            if (string.IsNullOrEmpty(trimmed))
                continue;

            if (!first) sb.Append(',');
            first = false;

            sb.Append("{\"text\":\"");
            EscapeString(sb, trimmed);
            sb.Append('"');

            // Style flags (always present, never omitted)
            sb.Append(",\"bold\":");
            sb.Append(span.Style.Bold ? "true" : "false");

            sb.Append(",\"italic\":");
            sb.Append(span.Style.Italic ? "true" : "false");

            sb.Append(",\"monospace\":");
            sb.Append(span.Style.Monospace ? "true" : "false");

            sb.Append(",\"strikeout\":");
            sb.Append(span.Style.Strikeout ? "true" : "false");

            sb.Append(",\"superscript\":");
            sb.Append(span.Style.Superscript ? "true" : "false");

            sb.Append(",\"subscript\":");
            sb.Append(span.Style.Subscript ? "true" : "false");

            sb.AppendFormat(",\"font_size\":{0:F2}", span.FontSize);

            // Link info
            sb.Append(",\"link\":");
            sb.Append(span.IsLink ? "true" : "false");

            sb.Append(",\"uri\":");
            if (span.IsLink && !string.IsNullOrEmpty(span.Uri))
            {
                sb.Append('"');
                EscapeString(sb, span.Uri);
                sb.Append('"');
            }
            else
            {
                sb.Append("false");
            }

            sb.Append('}');
        }

        sb.Append(']');
    }

    private static void SerializeListItems(StringBuilder sb, IReadOnlyList<ListItem> items)
    {
        sb.Append('[');

        bool first = true;
        foreach (var item in items)
        {
            if (!first) sb.Append(',');
            first = false;

            sb.Append("{\"spans\":");
            SerializeSpans(sb, item.Spans);

            sb.Append(",\"list_type\":\"");
            sb.Append(item.ListType.ToJsonString());
            sb.Append('"');

            sb.Append(",\"indent\":");
            sb.Append(item.Indent);

            sb.Append(",\"prefix\":");
            if (!string.IsNullOrEmpty(item.Prefix))
            {
                sb.Append('"');
                EscapeString(sb, item.Prefix);
                sb.Append('"');
            }
            else
            {
                sb.Append("false");
            }

            sb.Append('}');
        }

        sb.Append(']');
    }

    private static void SerializeTableRows(StringBuilder sb, IReadOnlyList<TableRow> rows)
    {
        sb.Append('[');

        bool firstRow = true;
        foreach (var row in rows)
        {
            if (!row.HasVisibleContent())
                continue;

            if (!firstRow) sb.Append(',');
            firstRow = false;

            sb.Append("{\"bbox\":[");
            sb.AppendFormat("{0:F2},{1:F2},{2:F2},{3:F2}",
                row.BBox.X0, row.BBox.Y0, row.BBox.X1, row.BBox.Y1);
            sb.Append("],\"cells\":[");

            bool firstCell = true;
            foreach (var cell in row.Cells)
            {
                if (!cell.HasVisibleContent())
                    continue;

                if (!firstCell) sb.Append(',');
                firstCell = false;

                sb.Append("{\"bbox\":[");
                sb.AppendFormat("{0:F2},{1:F2},{2:F2},{3:F2}",
                    cell.BBox.X0, cell.BBox.Y0, cell.BBox.X1, cell.BBox.Y1);
                sb.Append("],\"spans\":");
                SerializeSpans(sb, cell.Spans);
                sb.Append('}');
            }

            sb.Append("]}");
        }

        sb.Append(']');
    }

    private static void EscapeString(StringBuilder sb, string s)
    {
        foreach (char c in s)
        {
            switch (c)
            {
                case '"':
                    sb.Append("\\\"");
                    break;
                case '\\':
                    sb.Append("\\\\");
                    break;
                case '\n':
                    sb.Append("\\n");
                    break;
                case '\r':
                    sb.Append("\\r");
                    break;
                case '\t':
                    sb.Append("\\t");
                    break;
                default:
                    if (c < 32)
                    {
                        sb.AppendFormat("\\u{0:X4}", (int)c);
                    }
                    else
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }
    }
}
