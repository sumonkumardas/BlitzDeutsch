using BlitzDeutsch.Web.Data;
using BlitzDeutsch.Web.Models;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.EntityFrameworkCore;

namespace BlitzDeutsch.Web.Services;

public class OpenXmlDocxImportService(ApplicationDbContext dbContext) : IDocxImportService
{
    public async Task<DocxImportResult> ImportAsync(Stream docxStream, CancellationToken cancellationToken = default)
    {
        var result = new DocxImportResult();

        try
        {
            using var wordDoc = WordprocessingDocument.Open(docxStream, false);
            var body = wordDoc.MainDocumentPart?.Document?.Body;
            if (body is null)
            {
                return result;
            }

            // Pre-load existing German words for case-insensitive duplicate detection
            var existingGerman = await dbContext.WordEntries
                .Select(w => w.German.ToLower())
                .ToListAsync(cancellationToken);
            var existingSet = new HashSet<string>(existingGerman);

            foreach (var table in body.Descendants<Table>())
            {
                foreach (var row in table.Descendants<TableRow>())
                {
                    var cells = row.Descendants<TableCell>().ToList();
                    if (cells.Count < 3)
                    {
                        continue;
                    }

                    string german = GetCellText(cells[0]);
                    string pronunciation = GetCellText(cells[1]);
                    string english = GetCellText(cells[2]);

                    // Skip header rows (case-insensitive exact match)
                    if (string.Equals(german, "german", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(pronunciation, "pronunciation", StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(english, "english", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    // Skip completely empty rows
                    if (string.IsNullOrWhiteSpace(german) &&
                        string.IsNullOrWhiteSpace(pronunciation) &&
                        string.IsNullOrWhiteSpace(english))
                    {
                        continue;
                    }

                    result.TotalRows++;

                    // Validation for missing columns
                    if (string.IsNullOrWhiteSpace(german) ||
                        string.IsNullOrWhiteSpace(pronunciation) ||
                        string.IsNullOrWhiteSpace(english))
                    {
                        result.FailedRows++;
                        result.FailedRowDescriptions.Add(
                            $"Missing column(s): German='{german}', Pronunciation='{pronunciation}', English='{english}'");
                        continue;
                    }

                    var germanKey = german.ToLower();
                    if (existingSet.Contains(germanKey))
                    {
                        result.DuplicateRows++;
                        result.DuplicateGermanWords.Add(german);
                        continue;
                    }

                    var entry = new WordEntry
                    {
                        German = german,
                        Pronunciation = pronunciation,
                        English = english
                    };

                    dbContext.WordEntries.Add(entry);
                    existingSet.Add(germanKey);
                    result.InsertedRows++;
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            // For now, treat any parsing exception as a single failed "file"
            result.FailedRowDescriptions.Add($"Error while reading DOCX file: {ex.Message}");
        }

        return result;
    }

    private static string GetCellText(TableCell cell)
    {
        return string.Join(" ", cell.Descendants<Text>().Select(t => t.Text))
            .Trim();
    }
}


