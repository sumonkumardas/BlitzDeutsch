namespace BlitzDeutsch.Web.ViewModels;

public class PlayQuestionAdminViewModel
{
    public int PlayQuestionId { get; set; }
    public int PlaySessionId { get; set; }
    public int QuestionNumber { get; set; }
    public string QuestionType { get; set; } = string.Empty;

    public string German { get; set; } = string.Empty;
    public string Pronunciation { get; set; } = string.Empty;
    public string English { get; set; } = string.Empty;

    public bool IsAnswered { get; set; }
    public bool? IsCorrect { get; set; }
}


