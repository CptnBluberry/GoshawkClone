using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace CBE_Speaker_Manager.Services.Import;

/// <summary>
/// Interface for extracting text from documents
/// </summary>
public interface IDocumentReader
{
    /// <summary>
    /// Gets the supported file extensions (e.g., .docx, .pdf)
    /// </summary>
    string[] SupportedExtensions { get; }

    /// <summary>
    /// Extracts text content from a document
    /// </summary>
    /// <param name="filePath">Path to the document file</param>
    /// <returns>Extracted text content</returns>
    Task<string> ExtractTextAsync(string filePath);

    /// <summary>
    /// Extracts text content from a document stream
    /// </summary>
    /// <param name="stream">Document stream</param>
    /// <returns>Extracted text content</returns>
    Task<string> ExtractTextAsync(Stream stream);

    /// <summary>
    /// Gets metadata from the document
    /// </summary>
    /// <param name="filePath">Path to the document file</param>
    /// <returns>Document metadata</returns>
    Task<DocumentMetadata> GetMetadataAsync(string filePath);
}

/// <summary>
/// Metadata extracted from a document
/// </summary>
public class DocumentMetadata
{
    public string? Title { get; set; }
    public string? Author { get; set; }
    public string? Subject { get; set; }
    public string? Keywords { get; set; }
    public DateTime? CreatedDate { get; set; }
    public DateTime? ModifiedDate { get; set; }
    public int? PageCount { get; set; }
    public long FileSize { get; set; }
    public string FileName { get; set; } = string.Empty;
}
