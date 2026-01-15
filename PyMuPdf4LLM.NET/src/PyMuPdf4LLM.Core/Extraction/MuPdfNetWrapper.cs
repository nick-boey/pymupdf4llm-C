using System.Reflection;
using PyMuPdf4LLM.Models;

namespace PyMuPdf4LLM.Extraction;

/// <summary>
/// MuPDF.NET implementation of IMuPdfWrapper.
/// Uses reflection to support MuPDF.NET 3.x API.
/// </summary>
public sealed class MuPdfNetWrapper : IMuPdfWrapper
{
    private static Assembly? _mupdfAssembly;
    private static Type? _documentType;
    private static Type? _pageType;
    private static Type? _textPageType;
    private static PropertyInfo? _pageCountProperty;
    private static MethodInfo? _loadPageMethod;
    private static MethodInfo? _getTextPageMethod;
    private static MethodInfo? _extractDictMethod;
    private static readonly object _lockObj = new();

    private object? _document;
    private bool _disposed;

    private static void EnsureAssemblyLoaded()
    {
        if (_mupdfAssembly != null && _documentType != null)
            return;

        lock (_lockObj)
        {
            if (_mupdfAssembly != null && _documentType != null)
                return;

            // Load the assembly
            _mupdfAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "MuPDF.NET");

            if (_mupdfAssembly == null)
            {
                try
                {
                    _mupdfAssembly = Assembly.Load("MuPDF.NET");
                }
                catch
                {
                    var currentDir = Path.GetDirectoryName(typeof(MuPdfNetWrapper).Assembly.Location);
                    if (currentDir != null)
                    {
                        var mupdfPath = Path.Combine(currentDir, "MuPDF.NET.dll");
                        if (File.Exists(mupdfPath))
                        {
                            _mupdfAssembly = Assembly.LoadFrom(mupdfPath);
                        }
                    }
                }
            }

            if (_mupdfAssembly == null)
            {
                throw new InvalidOperationException(
                    "MuPDF.NET assembly could not be loaded. Ensure the MuPDF.NET NuGet package is installed.");
            }

            // Get Document type (MuPDF.NET 3.x uses "Document" class)
            _documentType = _mupdfAssembly.GetType("MuPDF.NET.Document")
                ?? throw new InvalidOperationException("Could not find MuPDF.NET.Document type.");

            _pageCountProperty = _documentType.GetProperty("PageCount")
                ?? throw new InvalidOperationException("Could not find PageCount property.");

            _loadPageMethod = _documentType.GetMethod("LoadPage", new[] { typeof(int) })
                ?? throw new InvalidOperationException("Could not find LoadPage method.");

            // Get Page type
            _pageType = _mupdfAssembly.GetType("MuPDF.NET.Page")
                ?? throw new InvalidOperationException("Could not find MuPDF.NET.Page type.");

            _getTextPageMethod = _pageType.GetMethod("GetTextPage")
                ?? throw new InvalidOperationException("Could not find GetTextPage method.");

            // Get TextPage type
            _textPageType = _mupdfAssembly.GetType("MuPDF.NET.TextPage")
                ?? throw new InvalidOperationException("Could not find MuPDF.NET.TextPage type.");

            _extractDictMethod = _textPageType.GetMethod("ExtractDict")
                ?? throw new InvalidOperationException("Could not find ExtractDict method.");
        }
    }

    public void Open(string path)
    {
        ThrowIfDisposed();
        EnsureAssemblyLoaded();

        try
        {
            // Document constructor accepts filename as first parameter
            // Document(String fileName, Byte[] stream, String fileType, Rect rect, Single width, Single height, Int32 fontSize)
            // We'll use the fileName-based constructor by passing nulls for other params
            _document = Activator.CreateInstance(_documentType!, path, null, null, null, 0f, 0f, 11);
        }
        catch (Exception ex)
        {
            var inner = ex.InnerException ?? ex;
            throw new InvalidOperationException($"Failed to open document: {inner.Message}", inner);
        }
    }

    public int PageCount
    {
        get
        {
            ThrowIfDisposed();
            if (_document == null)
                return 0;

            try
            {
                return (int)_pageCountProperty!.GetValue(_document)!;
            }
            catch
            {
                return 0;
            }
        }
    }

    public BBox GetPageBounds(int pageIndex)
    {
        ThrowIfDisposed();
        if (_document == null)
            throw new InvalidOperationException("Document not opened");

        try
        {
            // Load the page using LoadPage(int pageId)
            var page = _loadPageMethod!.Invoke(_document, new object[] { pageIndex });
            if (page == null)
                throw new InvalidOperationException("Failed to load page");

            // Get Rect property from Page
            var rectProp = _pageType!.GetProperty("Rect");
            if (rectProp != null)
            {
                dynamic rect = rectProp.GetValue(page)!;
                return new BBox((float)rect.X0, (float)rect.Y0, (float)rect.X1, (float)rect.Y1);
            }

            // Fallback: try MediaBox property
            var mediaBoxProp = _pageType.GetProperty("MediaBox");
            if (mediaBoxProp != null)
            {
                dynamic mediaBox = mediaBoxProp.GetValue(page)!;
                return new BBox((float)mediaBox.X0, (float)mediaBox.Y0, (float)mediaBox.X1, (float)mediaBox.Y1);
            }

            // Default A4 size
            return new BBox(0, 0, 595, 842);
        }
        catch (Exception ex)
        {
            var inner = ex.InnerException ?? ex;
            throw new InvalidOperationException($"Failed to get page bounds: {inner.Message}", inner);
        }
    }

    public IReadOnlyList<PageBlockData> ExtractPageBlocks(int pageIndex)
    {
        ThrowIfDisposed();
        if (_document == null)
            throw new InvalidOperationException("Document not opened");

        try
        {
            // Load the page
            var page = _loadPageMethod!.Invoke(_document, new object[] { pageIndex });
            if (page == null)
                throw new InvalidOperationException("Failed to load page");

            // Call GetTextPage(Rect clip, int flags, Matrix matrix)
            // Pass nulls/defaults to use default parameters
            var textPage = _getTextPageMethod!.Invoke(page, new object?[] { null, 0, null });
            if (textPage == null)
                throw new InvalidOperationException("Failed to get text page");

            // Call ExtractDict(Rect cropbox, bool sort)
            var pageInfo = _extractDictMethod!.Invoke(textPage, new object?[] { null, false });
            if (pageInfo == null)
                return new List<PageBlockData>();

            // Parse the PageInfo result
            return ParsePageInfo(pageInfo);
        }
        catch (Exception ex)
        {
            var inner = ex.InnerException ?? ex;
            throw new InvalidOperationException($"Failed to extract page blocks: {inner.Message}", inner);
        }
    }

    private List<PageBlockData> ParsePageInfo(object pageInfo)
    {
        var result = new List<PageBlockData>();

        // PageInfo has a Blocks property
        var blocksProp = pageInfo.GetType().GetProperty("Blocks");
        if (blocksProp == null)
            return result;

        var blocks = blocksProp.GetValue(pageInfo) as System.Collections.IEnumerable;
        if (blocks == null)
            return result;

        foreach (var block in blocks)
        {
            var blockData = ParseBlockInfo(block);
            result.Add(blockData);
        }

        return result;
    }

    private PageBlockData ParseBlockInfo(object blockInfo)
    {
        var type = blockInfo.GetType();

        // Get Type property (0 = text, 1 = image)
        int blockType = GetPropertyValue<int>(blockInfo, "Type", 0);

        // Get BBox
        BBox bbox = GetBBoxFromProperty(blockInfo, "Bbox");

        var lines = new List<PageLineData>();

        // Get Lines property
        var linesProp = type.GetProperty("Lines");
        if (linesProp != null)
        {
            var linesCollection = linesProp.GetValue(blockInfo) as System.Collections.IEnumerable;
            if (linesCollection != null)
            {
                foreach (var line in linesCollection)
                {
                    var lineData = ParseLineInfo(line);
                    lines.Add(lineData);
                }
            }
        }

        return new PageBlockData
        {
            Type = blockType,
            BBox = bbox,
            Lines = lines
        };
    }

    private PageLineData ParseLineInfo(object lineInfo)
    {
        BBox bbox = GetBBoxFromProperty(lineInfo, "Bbox");

        var spans = new List<PageSpanData>();

        var spansProp = lineInfo.GetType().GetProperty("Spans");
        if (spansProp != null)
        {
            var spansCollection = spansProp.GetValue(lineInfo) as System.Collections.IEnumerable;
            if (spansCollection != null)
            {
                foreach (var span in spansCollection)
                {
                    var spanData = ParseSpanInfo(span);
                    spans.Add(spanData);
                }
            }
        }

        return new PageLineData
        {
            BBox = bbox,
            Spans = spans
        };
    }

    private PageSpanData ParseSpanInfo(object spanInfo)
    {
        string text = GetPropertyValue<string>(spanInfo, "Text", "") ?? "";
        float fontSize = GetPropertyValue<float>(spanInfo, "Size", 12f);
        int flags = GetPropertyValue<int>(spanInfo, "Flags", 0);
        BBox bbox = GetBBoxFromProperty(spanInfo, "Bbox");

        return new PageSpanData
        {
            Text = text,
            FontSize = fontSize,
            Flags = flags,
            BBox = bbox
        };
    }

    private T GetPropertyValue<T>(object obj, string propertyName, T defaultValue)
    {
        var prop = obj.GetType().GetProperty(propertyName);
        if (prop == null)
            return defaultValue;

        var value = prop.GetValue(obj);
        if (value == null)
            return defaultValue;

        try
        {
            return (T)Convert.ChangeType(value, typeof(T));
        }
        catch
        {
            return defaultValue;
        }
    }

    private BBox GetBBoxFromProperty(object obj, string propertyName)
    {
        var prop = obj.GetType().GetProperty(propertyName);
        if (prop == null)
            return BBox.Empty;

        var value = prop.GetValue(obj);
        if (value == null)
            return BBox.Empty;

        try
        {
            // Try Rect type with X0, Y0, X1, Y1 properties
            var x0Prop = value.GetType().GetProperty("X0");
            var y0Prop = value.GetType().GetProperty("Y0");
            var x1Prop = value.GetType().GetProperty("X1");
            var y1Prop = value.GetType().GetProperty("Y1");

            if (x0Prop != null && y0Prop != null && x1Prop != null && y1Prop != null)
            {
                float x0 = Convert.ToSingle(x0Prop.GetValue(value));
                float y0 = Convert.ToSingle(y0Prop.GetValue(value));
                float x1 = Convert.ToSingle(x1Prop.GetValue(value));
                float y1 = Convert.ToSingle(y1Prop.GetValue(value));
                return new BBox(x0, y0, x1, y1);
            }

            // Try tuple-like structure with Item1..Item4
            var item1Prop = value.GetType().GetProperty("Item1");
            if (item1Prop != null)
            {
                float x0 = Convert.ToSingle(value.GetType().GetProperty("Item1")?.GetValue(value));
                float y0 = Convert.ToSingle(value.GetType().GetProperty("Item2")?.GetValue(value));
                float x1 = Convert.ToSingle(value.GetType().GetProperty("Item3")?.GetValue(value));
                float y1 = Convert.ToSingle(value.GetType().GetProperty("Item4")?.GetValue(value));
                return new BBox(x0, y0, x1, y1);
            }
        }
        catch
        {
            // Ignore parsing errors
        }

        return BBox.Empty;
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(MuPdfNetWrapper));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_document is IDisposable disposable)
            {
                disposable.Dispose();
            }
            _document = null;
            _disposed = true;
        }
    }
}
