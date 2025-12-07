namespace BlitzDeutsch.Web.Models;

public class PlayQuestion
{
    public int Id { get; set; }

    public int PlaySessionId { get; set; }
    public PlaySession? PlaySession { get; set; }

    public int WordEntryId { get; set; }
    public WordEntry? WordEntry { get; set; }

    public QuestionType QuestionType { get; set; }

    /// <summary>
    /// 1-based question order within the session.
    /// </summary>
    public int QuestionNumber { get; set; }

    public bool IsAnswered { get; set; }
    public bool? IsCorrect { get; set; }
}


