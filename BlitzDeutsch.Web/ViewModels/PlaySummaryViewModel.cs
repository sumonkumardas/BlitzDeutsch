namespace BlitzDeutsch.Web.ViewModels;

public class PlaySummaryViewModel
{
    public int PlaySessionId { get; set; }
    public int TotalQuestions { get; set; }
    public int RightAnswerCount { get; set; }
    public int WrongAnswerCount { get; set; }
    public double AccuracyPercent { get; set; }
    public string Letter { get; set; } = string.Empty;
}


