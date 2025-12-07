namespace BlitzDeutsch.Web.ViewModels;

public class PlayQuestionViewModel
{
    public int PlayQuestionId { get; set; }
    public int WordEntryId { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string QuestionTypeLabel { get; set; } = string.Empty;
    public int QuestionNumber { get; set; }
    public bool IsAnswered { get; set; }
    public bool? IsCorrect { get; set; }
    public string CorrectAnswer { get; set; } = string.Empty;
}


