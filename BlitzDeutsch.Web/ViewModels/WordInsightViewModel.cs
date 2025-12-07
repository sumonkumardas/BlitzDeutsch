namespace BlitzDeutsch.Web.ViewModels;

public class WordInsightViewModel
{
    public int WordEntryId { get; set; }
    public string German { get; set; } = string.Empty;
    public string English { get; set; } = string.Empty;

    public int WrongGermanToEnglishCount { get; set; }
    public int WrongEnglishToGermanCount { get; set; }
    public int WrongPronunciationToGermanCount { get; set; }
    public int WrongPronunciationToEnglishCount { get; set; }

     public int RightGermanToEnglishCount { get; set; }
     public int RightEnglishToGermanCount { get; set; }
     public int RightPronunciationToGermanCount { get; set; }
     public int RightPronunciationToEnglishCount { get; set; }

     public int TotalRight =>
         RightGermanToEnglishCount +
         RightEnglishToGermanCount +
         RightPronunciationToGermanCount +
         RightPronunciationToEnglishCount;

     public int TotalWrong =>
         WrongGermanToEnglishCount +
         WrongEnglishToGermanCount +
         WrongPronunciationToGermanCount +
         WrongPronunciationToEnglishCount;

     public double SuccessPercent =>
         TotalRight + TotalWrong == 0
             ? 0
             : (double)TotalRight / (TotalRight + TotalWrong) * 100.0;
}


