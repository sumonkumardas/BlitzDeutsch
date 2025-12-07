namespace BlitzDeutsch.Web.Services;

public class DocxImportResult
{
    public int TotalRows { get; set; }
    public int InsertedRows { get; set; }
    public int DuplicateRows { get; set; }
    public int FailedRows { get; set; }

    public List<string> FailedRowDescriptions { get; set; } = new();
    public List<string> DuplicateGermanWords { get; set; } = new();
}


