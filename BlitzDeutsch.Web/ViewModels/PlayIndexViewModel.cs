namespace BlitzDeutsch.Web.ViewModels;

public class PlayIndexViewModel
{
    public int TotalWordEntries { get; set; }
    public List<LetterWordStatViewModel> LetterStats { get; set; } = new();
}


