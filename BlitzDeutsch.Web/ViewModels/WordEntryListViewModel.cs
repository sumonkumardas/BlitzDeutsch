using BlitzDeutsch.Web.Models;

namespace BlitzDeutsch.Web.ViewModels;

public class WordEntryListViewModel
{
    public IEnumerable<WordEntry> Items { get; set; } = Enumerable.Empty<WordEntry>();

    public int PageIndex { get; set; }
    public int TotalPages { get; set; }

    public string? Search { get; set; }

    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;
}


