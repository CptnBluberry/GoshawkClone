using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Reads text content from PDF documents using PdfPig
/// </summary>
public class PdfDocumentReader : IDocumentReader
{
    public string[] SupportedExtensions => new[] { ".pdf" };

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
            var textBuilder = new StringBuilder();

            using var document = PdfDocument.Open(stream);

            foreach (var page in document.GetPages())
            {
                var text = page.Text;
                if (!string.IsNullOrWhiteSpace(text))
                {
                    textBuilder.AppendLine(text);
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
            using var document = PdfDocument.Open(filePath);
            var info = document.Information;

            var metadata = new DocumentMetadata
            {
                FileName = fileInfo.Name,
                FileSize = fileInfo.Length,
                Title = info?.Title,
                Author = info?.Author,
                Subject = info?.Subject,
                Keywords = info?.Keywords,
                PageCount = document.NumberOfPages
            };

            if (info?.CreationDate != null)
            {
                metadata.CreatedDate = DateTime.Parse(info.CreationDate);
            }

            return metadata;
        });
    }
}
