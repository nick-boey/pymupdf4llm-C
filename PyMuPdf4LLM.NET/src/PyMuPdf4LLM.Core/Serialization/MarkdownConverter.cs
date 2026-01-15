using System.Text;
using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Serialization;

/// <summary>
/// Converts blocks to markdown format.
/// </summary>
public static class MarkdownConverter
{
    /// <summary>
    /// Converts a single block to markdown.
    /// </summary>
    public static string BlockToMarkdown(Block block)
    {
        return block.Type switch
        {
            BlockType.Heading => HeadingToMarkdown(block),
            BlockType.Paragraph => ParagraphToMarkdown(block),
            BlockType.List => ListToMarkdown(block),
            BlockType.Table => TableToMarkdown(block),
            BlockType.Code => CodeToMarkdown(block),
            _ => SpansToMarkdown(block.Spans)
        };
    }

    /// <summary>
    /// Converts blocks to markdown.
    /// </summary>
    public static string BlocksToMarkdown(IEnumerable<Block> blocks)
    {
        var sb = new StringBuilder();
        bool first = true;

        foreach (var block in blocks)
        {
            string md = BlockToMarkdown(block);
            if (string.IsNullOrWhiteSpace(md))
                continue;

            if (!first)
                sb.AppendLine();

            sb.Append(md);
            first = false;
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts pages to markdown with page separators.
    /// </summary>
    public static string PagesToMarkdown(IEnumerable<IEnumerable<Block>> pages)
    {
        var sb = new StringBuilder();
        bool firstPage = true;

        foreach (var page in pages)
        {
            string pageMd = BlocksToMarkdown(page);
            if (string.IsNullOrWhiteSpace(pageMd))
                continue;

            if (!firstPage)
            {
                sb.AppendLine();
                sb.AppendLine("---");
                sb.AppendLine();
            }

            sb.Append(pageMd);
            firstPage = false;
        }

        return sb.ToString();
    }

    private static string HeadingToMarkdown(Block block)
    {
        int level = Math.Clamp(block.Level ?? 1, 1, 6);
        string prefix = new string('#', level);
        string text = SpansToMarkdown(block.Spans);
        return $"{prefix} {text}";
    }

    private static string ParagraphToMarkdown(Block block)
    {
        return SpansToMarkdown(block.Spans);
    }

    private static string CodeToMarkdown(Block block)
    {
        string text = string.Join("", block.Spans.Select(s => s.Text));
        return $"```\n{text}\n```";
    }

    private static string ListToMarkdown(Block block)
    {
        if (block.Items == null || block.Items.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();
        int numberedCounter = 1;

        foreach (var item in block.Items)
        {
            string indent = new string(' ', item.Indent * 2);

            string marker;
            if (item.ListType == ListType.Numbered)
            {
                marker = $"{numberedCounter}.";
                numberedCounter++;
            }
            else
            {
                marker = "-";
            }

            string text = SpansToMarkdown(item.Spans);
            sb.AppendLine($"{indent}{marker} {text}");
        }

        // Remove trailing newline
        if (sb.Length > 0 && sb[sb.Length - 1] == '\n')
            sb.Length--;
        if (sb.Length > 0 && sb[sb.Length - 1] == '\r')
            sb.Length--;

        return sb.ToString();
    }

    private static string TableToMarkdown(Block block)
    {
        if (block.Rows == null || block.Rows.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();

        // Find maximum column count
        int maxCols = block.Rows.Max(r => r.Cells.Count);
        if (maxCols == 0)
            return string.Empty;

        bool isHeaderRow = true;
        foreach (var row in block.Rows)
        {
            if (!row.HasVisibleContent())
                continue;

            sb.Append('|');

            // Output cells, padding if needed
            for (int i = 0; i < maxCols; i++)
            {
                if (i < row.Cells.Count)
                {
                    string cellText = SpansToMarkdown(row.Cells[i].Spans)
                        .Replace("|", "\\|")
                        .Replace("\n", " ");
                    sb.Append($" {cellText} |");
                }
                else
                {
                    sb.Append(" |");
                }
            }
            sb.AppendLine();

            // Add header separator after first row
            if (isHeaderRow)
            {
                sb.Append('|');
                for (int i = 0; i < maxCols; i++)
                {
                    sb.Append(" --- |");
                }
                sb.AppendLine();
                isHeaderRow = false;
            }
        }

        // Remove trailing newline
        if (sb.Length > 0 && sb[sb.Length - 1] == '\n')
            sb.Length--;
        if (sb.Length > 0 && sb[sb.Length - 1] == '\r')
            sb.Length--;

        return sb.ToString();
    }

    private static string SpansToMarkdown(IReadOnlyList<TextSpan> spans)
    {
        if (spans.Count == 0)
            return string.Empty;

        var sb = new StringBuilder();

        foreach (var span in spans)
        {
            string text = span.Text;
            if (string.IsNullOrEmpty(text))
                continue;

            // Apply inline formatting
            bool needsBold = span.Style.Bold;
            bool needsItalic = span.Style.Italic;
            bool needsCode = span.Style.Monospace;
            bool needsStrike = span.Style.Strikeout;
            bool isLink = span.IsLink && !string.IsNullOrEmpty(span.Uri);

            // Escape markdown special characters in text (except when in code)
            if (!needsCode)
            {
                text = EscapeMarkdown(text);
            }

            // Apply formatting in order: link > bold > italic > strikeout > code
            if (needsCode)
            {
                text = $"`{text}`";
            }

            if (needsStrike)
            {
                text = $"~~{text}~~";
            }

            if (needsItalic && !needsCode)
            {
                text = $"*{text}*";
            }

            if (needsBold && !needsCode)
            {
                text = $"**{text}**";
            }

            if (isLink)
            {
                text = $"[{text}]({span.Uri})";
            }

            // Handle superscript/subscript
            if (span.Style.Superscript)
            {
                text = $"^{text}^";
            }
            else if (span.Style.Subscript)
            {
                text = $"~{text}~";
            }

            sb.Append(text);
        }

        return sb.ToString();
    }

    private static string EscapeMarkdown(string text)
    {
        // Escape characters that have meaning in markdown
        // Being conservative - only escape when needed
        return text
            .Replace("\\", "\\\\")
            .Replace("*", "\\*")
            .Replace("_", "\\_")
            .Replace("`", "\\`")
            .Replace("[", "\\[")
            .Replace("]", "\\]");
    }
}
