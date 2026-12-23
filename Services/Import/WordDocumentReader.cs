using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Reads text content from Word (.docx) documents
/// </summary>
public class WordDocumentReader : IDocumentReader
{
    public string[] SupportedExtensions => new[] { ".docx" };

    public async Task<string> ExtractTextAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentNullException(nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Document not found", filePath);

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        return await ExtractTextAsync(stream);
    }

    public async Task<string> ExtractTextAsync(Stream stream)
    {
        if (stream == null)
            throw new ArgumentNullException(nameof(stream));

        if (!stream.CanRead)
            throw new ArgumentException("Stream must be readable", nameof(stream));

        return await Task.Run(() =>
        {
            using var document = WordprocessingDocument.Open(stream, false);
            var body = document.MainDocumentPart?.Document.Body;
            if (body == null)
                return string.Empty;

            var textBuilder = new StringBuilder();

            foreach (var paragraph in body.Descendants<Paragraph>())
            {
                var paragraphText = paragraph.InnerText;
                if (!string.IsNullOrWhiteSpace(paragraphText))
                {
                    textBuilder.AppendLine(paragraphText.Trim());
                }
            }

            return textBuilder.ToString();
        });
    }

    public async Task<DocumentMetadata> GetMetadataAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            throw new ArgumentNullException(nameof(filePath));

        if (!File.Exists(filePath))
            throw new FileNotFoundException("Document not found", filePath);

        var fileInfo = new FileInfo(filePath);

        return await Task.Run(() =>
        {
            var metadata = new DocumentMetadata
            {
                FileName = fileInfo.Name,
                FileSize = fileInfo.Length
            };

            try
            {
                using var document = WordprocessingDocument.Open(filePath, false);

                // Count paragraphs as a proxy for page count
                var paragraphCount = document.MainDocumentPart?.Document.Body?.
                    Descendants<Paragraph>().Count() ?? 0;
                metadata.PageCount = (paragraphCount / 30) + 1; // Rough estimate
            }
            catch
            {
                // Metadata extraction is optional - just return basic file info
            }

            return metadata;
        });
    }
}
