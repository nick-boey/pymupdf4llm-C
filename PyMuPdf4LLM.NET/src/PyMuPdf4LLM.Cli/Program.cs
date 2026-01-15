using System.Diagnostics;

namespace PyMuPdf4LLM.Cli;

/// <summary>
/// CLI tool for converting PDF documents to Markdown.
/// </summary>
public static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 1;
        }

        string inputPath = args[0];
        string? outputPath = args.Length > 1 ? args[1] : null;

        // Check if input is a directory or a file
        if (Directory.Exists(inputPath))
        {
            return await ProcessFolderAsync(inputPath, outputPath);
        }
        else if (File.Exists(inputPath))
        {
            return await ProcessFileAsync(inputPath, outputPath);
        }
        else
        {
            Console.Error.WriteLine($"Error: Path not found: {inputPath}");
            return 1;
        }
    }

    private static void PrintUsage()
    {
        Console.WriteLine("PyMuPdf4LLM - PDF to Markdown Converter");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  pymupdf4llm <input-folder>              Convert all PDFs in folder to Markdown");
        Console.WriteLine("  pymupdf4llm <input-folder> <output-folder>  Convert PDFs to specified output folder");
        Console.WriteLine("  pymupdf4llm <input.pdf>                 Convert single PDF to Markdown");
        Console.WriteLine("  pymupdf4llm <input.pdf> <output.md>     Convert PDF to specified output file");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  pymupdf4llm ./documents");
        Console.WriteLine("  pymupdf4llm ./documents ./output");
        Console.WriteLine("  pymupdf4llm report.pdf");
        Console.WriteLine("  pymupdf4llm report.pdf report.md");
    }

    private static async Task<int> ProcessFolderAsync(string inputFolder, string? outputFolder)
    {
        outputFolder ??= inputFolder;

        // Ensure output folder exists
        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
        }

        var pdfFiles = Directory.GetFiles(inputFolder, "*.pdf", SearchOption.TopDirectoryOnly);

        if (pdfFiles.Length == 0)
        {
            Console.WriteLine($"No PDF files found in: {inputFolder}");
            return 0;
        }

        Console.WriteLine($"Found {pdfFiles.Length} PDF file(s) in: {inputFolder}");
        Console.WriteLine($"Output folder: {outputFolder}");
        Console.WriteLine(new string('-', 60));

        var totalStopwatch = Stopwatch.StartNew();
        int successCount = 0;
        int failCount = 0;

        foreach (var pdfFile in pdfFiles)
        {
            string fileName = Path.GetFileNameWithoutExtension(pdfFile);
            string outputFile = Path.Combine(outputFolder, fileName + ".md");

            var result = await ProcessSingleFileAsync(pdfFile, outputFile);
            if (result)
                successCount++;
            else
                failCount++;
        }

        totalStopwatch.Stop();

        Console.WriteLine(new string('-', 60));
        Console.WriteLine($"Completed: {successCount} succeeded, {failCount} failed");
        Console.WriteLine($"Total time: {totalStopwatch.Elapsed.TotalSeconds:F2}s");

        return failCount > 0 ? 1 : 0;
    }

    private static async Task<int> ProcessFileAsync(string inputFile, string? outputFile)
    {
        if (!inputFile.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine($"Error: Input file must be a PDF: {inputFile}");
            return 1;
        }

        outputFile ??= Path.ChangeExtension(inputFile, ".md");

        var result = await ProcessSingleFileAsync(inputFile, outputFile);
        return result ? 0 : 1;
    }

    private static async Task<bool> ProcessSingleFileAsync(string inputFile, string outputFile)
    {
        string fileName = Path.GetFileName(inputFile);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            Console.Write($"Processing: {fileName}...");

            using var extractor = new PdfExtractor();
            await extractor.ExtractToMarkdownAsync(inputFile, outputFile);

            stopwatch.Stop();

            var fileInfo = new FileInfo(outputFile);
            Console.WriteLine($" done ({stopwatch.Elapsed.TotalSeconds:F2}s, {FormatFileSize(fileInfo.Length)})");

            return true;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            Console.WriteLine($" FAILED ({stopwatch.Elapsed.TotalSeconds:F2}s)");
            var inner = ex.InnerException ?? ex;
            Console.Error.WriteLine($"  Error: {inner.Message}");
            if (inner.InnerException != null)
                Console.Error.WriteLine($"  Inner: {inner.InnerException.Message}");
            return false;
        }
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes < 1024)
            return $"{bytes} B";
        if (bytes < 1024 * 1024)
            return $"{bytes / 1024.0:F1} KB";
        return $"{bytes / (1024.0 * 1024.0):F1} MB";
    }
}
