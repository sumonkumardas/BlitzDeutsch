namespace BlitzDeutsch.Web.ViewModels;

public class PlayPageViewModel
{
    public int PlaySessionId { get; set; }

    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }
    public int PageSize { get; set; }

    public int MaxQuestions { get; set; }
    public int FirstQuestionNumber { get; set; }
    public int LastQuestionNumber { get; set; }

    public int RightAnswerCount { get; set; }
    public int WrongAnswerCount { get; set; }
    public int AnsweredCount { get; set; }
    public double ProgressPercent { get; set; }

    public bool IsFirstPage => CurrentPage <= 1;
    public bool IsLastPage => CurrentPage >= TotalPages;

    public string? ErrorMessage { get; set; }

    public List<PlayQuestionViewModel> Questions { get; set; } = new();

    public bool IsPageComplete => Questions.All(q => q.IsAnswered);
}


