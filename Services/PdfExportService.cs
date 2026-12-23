namespace CBE_Speaker_Manager.Services;

using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

/// <summary>
/// Service for generating PDF exports of selected speakers using QuestPDF
/// </summary>
public static class PdfExportService
{
    public static async Task<string> SaveAsync(string name, byte[] bytes)
    {
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        if (!Directory.Exists(folder))
            folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        if (!Directory.Exists(folder))
            folder = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (!Directory.Exists(folder))
            throw new DirectoryNotFoundException("No available folder for PDF export.");

        foreach (var ch in Path.GetInvalidFileNameChars())
            name = name.Replace(ch, '_');

        var path = Path.Combine(folder, $"{name}_{DateTime.Now:yyyyMMdd_HHmmss_fff}.pdf");
        await using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await stream.WriteAsync(bytes);
        return path;
    }

    public static byte[] GeneratePdf(List<Dictionary<string, object>> speakers)
    {
        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.DefaultTextStyle(x => x.FontSize(11));
                
                page.Header()
                    .Text("CBE Speaker Selection List")
                    .SemiBold().FontSize(20).FontColor(Colors.Green.Darken2)
                    .AlignCenter();
                
                page.Content()
                    .PaddingVertical(20)
                    .Column(column =>
                    {
                        column.Item().Text($"Generated: {DateTime.Now:MMMM dd, yyyy HH:mm}")
                            .FontSize(10).FontColor(Colors.Grey.Medium);
                        
                        column.Item().PaddingTop(20);
                        
                        column.Item().Text($"Total Speakers: {speakers.Count}")
                            .FontSize(14).SemiBold().FontColor(Colors.Green.Darken2);
                        
                        column.Item().PaddingTop(20);
                        
                        // Speaker cards
                        foreach (var speaker in speakers)
                        {
                            column.Item().PaddingBottom(15)
                                .Element(container => CreateSpeakerCard(container, speaker));
                        }
                    });
                
                page.Footer()
                    .AlignCenter()
                    .Text(text =>
                    {
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
            });
        }).GeneratePdf();
    }
    
    private static void CreateSpeakerCard(IContainer container, Dictionary<string, object> speaker)
    {
        container.Border(1).BorderColor(Colors.Grey.Lighten2)
            .Padding(15).Background(Colors.Grey.Lighten3)
            .Column(column =>
            {
                column.Item().Text(speaker["Name"].ToString() ?? "Unknown")
                    .FontSize(16).SemiBold().FontColor(Colors.Green.Darken3);
                
                column.Item().PaddingTop(5)
                    .Text($"Info: {speaker["Info"]}")
                    .FontSize(12).FontColor(Colors.Grey.Darken2);
                
                column.Item().PaddingTop(3)
                    .Text($"Notes: {speaker["Notes"]}")
                    .FontSize(12).FontColor(Colors.Grey.Darken2);
            });
    }
}