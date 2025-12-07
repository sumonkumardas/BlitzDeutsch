namespace BlitzDeutsch.Web.Models;

public class WordInsight
{
    public int Id { get; set; }

    public int WordEntryId { get; set; }
    public WordEntry? WordEntry { get; set; }

    public int WrongGermanToEnglishCount { get; set; }
    public int WrongEnglishToGermanCount { get; set; }
    public int WrongPronunciationToGermanCount { get; set; }
    public int WrongPronunciationToEnglishCount { get; set; }

    public int RightGermanToEnglishCount { get; set; }
    public int RightEnglishToGermanCount { get; set; }
    public int RightPronunciationToGermanCount { get; set; }
    public int RightPronunciationToEnglishCount { get; set; }
}


