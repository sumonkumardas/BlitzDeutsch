namespace BlitzDeutsch.Web.ViewModels;

public class SubmitAnswerRequest
{
    public int PlaySessionId { get; set; }
    public int PlayQuestionId { get; set; }
    public int WordEntryId { get; set; }
    public string QuestionType { get; set; } = string.Empty;
    public string UserAnswer { get; set; } = string.Empty;
}


