using Microsoft.AspNetCore.Http;

namespace BlitzDeutsch.Web.Services;

public interface IDocxImportService
{
    Task<DocxImportResult> ImportAsync(Stream docxStream, CancellationToken cancellationToken = default);
}


