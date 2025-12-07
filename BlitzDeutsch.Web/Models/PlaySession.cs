using System.ComponentModel.DataAnnotations;

namespace BlitzDeutsch.Web.Models;

public class PlaySession
{
    public int Id { get; set; }

    public int UserId { get; set; }
    public AppUser? User { get; set; }

    public int RightAnswerCount { get; set; }
    public int WrongAnswerCount { get; set; }

    public DateTime CreatedDate { get; set; }

    /// <summary>
    /// Total questions in this session (for the chosen letter).
    /// </summary>
    public int MaxQuestions { get; set; }

    /// <summary>
    /// Randomly selected letter for this session (for debugging/summary).
    /// </summary>
    [MaxLength(1)]
    public string Letter { get; set; } = string.Empty;

    public ICollection<PlayQuestion> Questions { get; set; } = new List<PlayQuestion>();
}


