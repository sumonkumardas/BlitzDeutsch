using System.Security.Claims;
using BlitzDeutsch.Web.Data;
using BlitzDeutsch.Web.Models;
using BlitzDeutsch.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlitzDeutsch.Web.Controllers;

[Authorize]
public class PlayController(ApplicationDbContext dbContext) : Controller
{
    private const int PageSize = 10;
    private static readonly Random Random = new();

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var vm = await BuildIndexViewModelAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Insights()
    {
        var insights = await dbContext.WordInsights
            .Include(wi => wi.WordEntry)
            .OrderByDescending(wi =>
                wi.WrongGermanToEnglishCount +
                wi.WrongEnglishToGermanCount +
                wi.WrongPronunciationToGermanCount +
                wi.WrongPronunciationToEnglishCount)
            .ToListAsync();

        var vm = insights
            .Where(i => i.WordEntry != null)
            .Select(i => new WordInsightViewModel
            {
                WordEntryId = i.WordEntryId,
                German = i.WordEntry!.German,
                English = i.WordEntry!.English,
                WrongGermanToEnglishCount = i.WrongGermanToEnglishCount,
                WrongEnglishToGermanCount = i.WrongEnglishToGermanCount,
                WrongPronunciationToGermanCount = i.WrongPronunciationToGermanCount,
                WrongPronunciationToEnglishCount = i.WrongPronunciationToEnglishCount,
                RightGermanToEnglishCount = i.RightGermanToEnglishCount,
                RightEnglishToGermanCount = i.RightEnglishToGermanCount,
                RightPronunciationToGermanCount = i.RightPronunciationToGermanCount,
                RightPronunciationToEnglishCount = i.RightPronunciationToEnglishCount
            })
            .ToList();

        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Questions()
    {
        var userId = GetCurrentUserId();

        var questions = await dbContext.PlayQuestions
            .Include(q => q.WordEntry)
            .Include(q => q.PlaySession)
            .Where(q => q.PlaySession != null && q.PlaySession.UserId == userId)
            .OrderBy(q => q.PlaySessionId)
            .ThenBy(q => q.QuestionNumber)
            .ToListAsync();

        var vm = questions
            .Select(q => new PlayQuestionAdminViewModel
            {
                PlayQuestionId = q.Id,
                PlaySessionId = q.PlaySessionId,
                QuestionNumber = q.QuestionNumber,
                QuestionType = q.QuestionType.ToString(),
                German = q.WordEntry?.German ?? string.Empty,
                Pronunciation = q.WordEntry?.Pronunciation ?? string.Empty,
                English = q.WordEntry?.English ?? string.Empty,
                IsAnswered = q.IsAnswered,
                IsCorrect = q.IsCorrect
            })
            .ToList();

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMyQuestions()
    {
        var userId = GetCurrentUserId();

        var sessions = await dbContext.PlaySessions
            .Include(s => s.Questions)
            .Where(s => s.UserId == userId)
            .ToListAsync();

        foreach (var session in sessions)
        {
            dbContext.PlayQuestions.RemoveRange(session.Questions);
        }

        await dbContext.SaveChangesAsync();

        return RedirectToAction(nameof(Questions));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Start(string? letter)
    {
        var userId = GetCurrentUserId();

        if (!await dbContext.WordEntries.AnyAsync())
        {
            ModelState.AddModelError(string.Empty, "No words available to play. Please upload vocabulary first.");
            return View("Index");
        }

        List<char>? chosenLetters = null;
        if (!string.IsNullOrWhiteSpace(letter))
        {
            var normalized = letter
                .Where(char.IsLetter)
                .Select(char.ToLowerInvariant)
                .Distinct()
                .ToList();

            if (normalized.Count == 0)
            {
                ModelState.AddModelError(string.Empty,
                    "Please enter letters A–Z (e.g. A or ABC), or leave blank for random.");
                var vmError = await BuildIndexViewModelAsync();
                return View("Index", vmError);
            }

            chosenLetters = normalized;
        }

        var session = await CreateNewSessionAsync(userId, chosenLetters);
        if (session is null)
        {
            if (chosenLetters is { Count: > 0 })
            {
                var lettersDisplay = string.Join("", chosenLetters.Select(char.ToUpperInvariant));
                ModelState.AddModelError(string.Empty,
                    $"No words found for the letters '{lettersDisplay}'. Try other letters or leave blank for random.");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Could not start a session because no suitable words were found.");
            }

            var vmError = await BuildIndexViewModelAsync();
            return View("Index", vmError);
        }

        return await LoadPageAsync(session.Id, 1);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NextPage(int playSessionId, int currentPage)
    {
        var userId = GetCurrentUserId();
        var session = await dbContext.PlaySessions
            .FirstOrDefaultAsync(s => s.Id == playSessionId && s.UserId == userId);

        if (session is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var totalPages = GetTotalPages(session.MaxQuestions);
        if (currentPage < 1 || currentPage > totalPages)
        {
            currentPage = 1;
        }

        if (await HasUnansweredQuestionsOnPageAsync(session.Id, currentPage))
        {
            return await LoadPageAsync(session.Id, currentPage,
                "Please answer all questions on this page before continuing.");
        }

        var nextPage = Math.Min(currentPage + 1, totalPages);
        return await LoadPageAsync(session.Id, nextPage);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SkipSession(int playSessionId)
    {
        var userId = GetCurrentUserId();

        var session = await dbContext.PlaySessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == playSessionId && s.UserId == userId);

        if (session != null)
        {
            dbContext.PlayQuestions.RemoveRange(session.Questions);
            dbContext.PlaySessions.Remove(session);
            await dbContext.SaveChangesAsync();
        }

        var newSession = await CreateNewSessionAsync(userId);
        if (newSession is null)
        {
            ModelState.AddModelError(string.Empty, "Could not start a new session because no suitable words were found.");
            return View("Index");
        }

        return await LoadPageAsync(newSession.Id, 1);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Finish(int playSessionId, int currentPage)
    {
        var userId = GetCurrentUserId();
        var session = await dbContext.PlaySessions
            .FirstOrDefaultAsync(s => s.Id == playSessionId && s.UserId == userId);

        if (session is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var totalPages = GetTotalPages(session.MaxQuestions);
        if (currentPage < 1 || currentPage > totalPages)
        {
            currentPage = totalPages;
        }

        if (await HasUnansweredQuestionsOnPageAsync(session.Id, currentPage))
        {
            return await LoadPageAsync(session.Id, currentPage,
                "Please answer all questions on this page before finishing.");
        }

        var summary = new PlaySummaryViewModel
        {
            PlaySessionId = session.Id,
            TotalQuestions = session.MaxQuestions,
            RightAnswerCount = session.RightAnswerCount,
            WrongAnswerCount = session.WrongAnswerCount,
            AccuracyPercent = session.MaxQuestions == 0
                ? 0
                : (double)session.RightAnswerCount / session.MaxQuestions * 100.0,
            Letter = session.Letter
        };

        var questions = dbContext.PlayQuestions.Where(q => q.PlaySessionId == session.Id);
        dbContext.PlayQuestions.RemoveRange(questions);
        await dbContext.SaveChangesAsync();

        return View("Summary", summary);
    }

    [HttpPost]
    public async Task<IActionResult> SubmitAnswer([FromBody] SubmitAnswerRequest request)
    {
        var userId = GetCurrentUserId();

        var session = await dbContext.PlaySessions
            .FirstOrDefaultAsync(s => s.Id == request.PlaySessionId && s.UserId == userId);

        if (session is null)
        {
            return NotFound();
        }

        var question = await dbContext.PlayQuestions
            .Include(q => q.WordEntry)
            .FirstOrDefaultAsync(q => q.Id == request.PlayQuestionId && q.PlaySessionId == session.Id);

        if (question is null || question.WordEntry is null)
        {
            return NotFound();
        }

        if (question.IsAnswered)
        {
            var alreadyAnsweredCount = await dbContext.PlayQuestions
                .CountAsync(q => q.PlaySessionId == session.Id && q.IsAnswered);

            var existingProgress = session.MaxQuestions == 0
                ? 0
                : (double)alreadyAnsweredCount / session.MaxQuestions * 100.0;

            return Json(new
            {
                isCorrect = question.IsCorrect ?? false,
                rightAnswerCount = session.RightAnswerCount,
                wrongAnswerCount = session.WrongAnswerCount,
                answeredCount = alreadyAnsweredCount,
                progressPercent = existingProgress
            });
        }

        var trimmedAnswer = (request.UserAnswer ?? string.Empty).Trim();
        var isCorrect = EvaluateAnswer(question, question.WordEntry, trimmedAnswer);

        question.IsAnswered = true;
        question.IsCorrect = isCorrect;

        if (isCorrect)
        {
            session.RightAnswerCount++;
        }
        else
        {
            session.WrongAnswerCount++;
        }

        await IncrementWordInsightAsync(question, isCorrect);

        await dbContext.SaveChangesAsync();

        var answeredCount = await dbContext.PlayQuestions
            .CountAsync(q => q.PlaySessionId == session.Id && q.IsAnswered);

        var progressPercent = session.MaxQuestions == 0
            ? 0
            : (double)answeredCount / session.MaxQuestions * 100.0;

        return Json(new
        {
            isCorrect,
            rightAnswerCount = session.RightAnswerCount,
            wrongAnswerCount = session.WrongAnswerCount,
            answeredCount,
            progressPercent
        });
    }

    private int GetCurrentUserId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.Parse(idValue!);
    }

    private static int GetTotalPages(int maxQuestions) =>
        maxQuestions <= 0 ? 1 : (int)Math.Ceiling(maxQuestions / (double)PageSize);

    private async Task<bool> HasUnansweredQuestionsOnPageAsync(int playSessionId, int page)
    {
        var firstQuestion = (page - 1) * PageSize + 1;
        var session = await dbContext.PlaySessions.FindAsync(playSessionId);
        if (session is null)
        {
            return false;
        }

        var lastQuestion = Math.Min(page * PageSize, session.MaxQuestions);

        return await dbContext.PlayQuestions.AnyAsync(q =>
            q.PlaySessionId == playSessionId &&
            q.QuestionNumber >= firstQuestion &&
            q.QuestionNumber <= lastQuestion &&
            !q.IsAnswered);
    }

    private async Task<PlaySession?> CreateNewSessionAsync(int userId, IEnumerable<char>? forcedLetters = null)
    {
        var allWords = await dbContext.WordEntries.ToListAsync();
        var grouped = allWords
            .Where(w => !string.IsNullOrWhiteSpace(w.German))
            .GroupBy(w => char.ToLowerInvariant(w.German[0]))
            .ToDictionary(g => g.Key, g => g.ToList());

        List<WordEntry> selectedWords;
        string letterLabel;

        if (forcedLetters is { } letters && letters.Any())
        {
            var distinctLetters = letters
                .Select(char.ToLowerInvariant)
                .Distinct()
                .ToList();

            selectedWords = distinctLetters
                .SelectMany(l => grouped.TryGetValue(l, out var list) ? list : new List<WordEntry>())
                .DistinctBy(w => w.Id)
                .ToList();

            if (!selectedWords.Any())
            {
                return null;
            }

            letterLabel = string.Join("", distinctLetters.Select(char.ToUpperInvariant));
        }
        else
        {
            if (!grouped.Any())
            {
                return null;
            }

            var keys = grouped.Keys.ToList();
            var chosen = keys[Random.Next(keys.Count)];
            selectedWords = grouped[chosen];
            letterLabel = char.ToUpperInvariant(chosen).ToString();
        }

        var session = new PlaySession
        {
            UserId = userId,
            RightAnswerCount = 0,
            WrongAnswerCount = 0,
            CreatedDate = DateTime.UtcNow,
            MaxQuestions = selectedWords.Count,
            Letter = letterLabel
        };

        dbContext.PlaySessions.Add(session);
        await dbContext.SaveChangesAsync();

        var questions = CreateQuestionsForSession(session.Id, selectedWords);
        dbContext.PlayQuestions.AddRange(questions);
        await dbContext.SaveChangesAsync();

        return session;
    }

    private async Task<PlayIndexViewModel> BuildIndexViewModelAsync()
    {
        var allWords = await dbContext.WordEntries.ToListAsync();
        var totalWordEntries = allWords.Count;
        var letterStats = allWords
            .Where(w => !string.IsNullOrWhiteSpace(w.German))
            .GroupBy(w => char.ToUpperInvariant(w.German[0]))
            .OrderBy(g => g.Key)
            .Select(g => new LetterWordStatViewModel
            {
                Letter = g.Key,
                Count = g.Count()
            })
            .ToList();

        return new PlayIndexViewModel
        {
            TotalWordEntries = totalWordEntries,
            LetterStats = letterStats
        };
    }

    private static IEnumerable<PlayQuestion> CreateQuestionsForSession(int playSessionId, List<WordEntry> words)
    {
        // Shuffle
        var shuffled = words.OrderBy(_ => Random.Next()).ToList();

        var types = Enum.GetValues<QuestionType>();

        var questions = new List<PlayQuestion>();
        var number = 1;

        foreach (var word in shuffled)
        {
            var type = types[Random.Next(types.Length)];

            var question = new PlayQuestion
            {
                PlaySessionId = playSessionId,
                WordEntryId = word.Id,
                QuestionType = type,
                QuestionNumber = number++,
                IsAnswered = false,
                IsCorrect = null
            };

            questions.Add(question);
        }

        return questions;
    }

    private async Task<IActionResult> LoadPageAsync(int playSessionId, int page, string? errorMessage = null)
    {
        var userId = GetCurrentUserId();

        var session = await dbContext.PlaySessions
            .FirstOrDefaultAsync(s => s.Id == playSessionId && s.UserId == userId);

        if (session is null)
        {
            return RedirectToAction(nameof(Index));
        }

        var totalPages = GetTotalPages(session.MaxQuestions);
        if (page < 1)
        {
            page = 1;
        }
        else if (page > totalPages)
        {
            page = totalPages;
        }

        var firstQuestion = (page - 1) * PageSize + 1;
        var lastQuestion = Math.Min(page * PageSize, session.MaxQuestions);

        var questions = await dbContext.PlayQuestions
            .Include(q => q.WordEntry)
            .Where(q => q.PlaySessionId == session.Id &&
                        q.QuestionNumber >= firstQuestion &&
                        q.QuestionNumber <= lastQuestion)
            .OrderBy(q => q.QuestionNumber)
            .ToListAsync();

        var answeredCount = await dbContext.PlayQuestions
            .CountAsync(q => q.PlaySessionId == session.Id && q.IsAnswered);

        var progressPercent = session.MaxQuestions == 0
            ? 0
            : (double)answeredCount / session.MaxQuestions * 100.0;

        var vm = new PlayPageViewModel
        {
            PlaySessionId = session.Id,
            CurrentPage = page,
            TotalPages = totalPages,
            PageSize = PageSize,
            MaxQuestions = session.MaxQuestions,
            FirstQuestionNumber = firstQuestion,
            LastQuestionNumber = lastQuestion,
            RightAnswerCount = session.RightAnswerCount,
            WrongAnswerCount = session.WrongAnswerCount,
            AnsweredCount = answeredCount,
            ProgressPercent = progressPercent,
            ErrorMessage = errorMessage,
            Questions = questions.Select(q =>
            {
                var (questionText, label) = BuildQuestionText(q);
                var correct = BuildCorrectAnswer(q);
                return new PlayQuestionViewModel
                {
                    PlayQuestionId = q.Id,
                    WordEntryId = q.WordEntryId,
                    QuestionNumber = q.QuestionNumber,
                    QuestionText = questionText,
                    QuestionTypeLabel = label,
                    IsAnswered = q.IsAnswered,
                    IsCorrect = q.IsCorrect,
                    CorrectAnswer = correct
                };
            }).ToList()
        };

        return View("PlayPage", vm);
    }

    private static (string questionText, string label) BuildQuestionText(PlayQuestion question)
    {
        if (question.WordEntry is null)
        {
            return ("", "");
        }

        return question.QuestionType switch
        {
            QuestionType.GermanToEnglish =>
                ($"{question.WordEntry.German}", "German → English"),
            QuestionType.EnglishToGerman =>
                ($"{question.WordEntry.English}", "English → German"),
            QuestionType.PronunciationToGerman =>
                ($"{question.WordEntry.Pronunciation}", "Pronunciation → German"),
            QuestionType.PronunciationToEnglish =>
                ($"{question.WordEntry.Pronunciation}", "Pronunciation → English"),
            _ => ("", string.Empty)
        };
    }

    private static string BuildCorrectAnswer(PlayQuestion question)
    {
        if (question.WordEntry is null)
        {
            return string.Empty;
        }

        return question.QuestionType switch
        {
            QuestionType.GermanToEnglish or QuestionType.PronunciationToEnglish
                => question.WordEntry.English,
            QuestionType.EnglishToGerman or QuestionType.PronunciationToGerman
                => question.WordEntry.German,
            _ => string.Empty
        };
    }

    private static bool EvaluateAnswer(PlayQuestion question, WordEntry word, string userAnswer)
    {
        if (string.IsNullOrWhiteSpace(userAnswer))
        {
            return false;
        }

        return question.QuestionType switch
        {
            QuestionType.GermanToEnglish or QuestionType.PronunciationToEnglish
                => EvaluateEnglishAnswer(word.English, userAnswer),
            QuestionType.EnglishToGerman or QuestionType.PronunciationToGerman
                => EvaluateGermanAnswer(word.German, userAnswer),
            _ => false
        };
    }

    private static bool EvaluateGermanAnswer(string expectedGerman, string userAnswer)
    {
        var expected = NormalizeGerman(expectedGerman);
        var actual = NormalizeGerman(userAnswer);

        var similarity = Similarity(expected, actual);
        return similarity >= 0.60;
    }

    private static bool EvaluateEnglishAnswer(string expectedEnglish, string userAnswer)
    {
        var options = SplitEnglishOptions(expectedEnglish);
        var normalizedUser = NormalizeEnglish(userAnswer);

        foreach (var option in options)
        {
            var normalizedOption = NormalizeEnglish(option);
            var similarity = Similarity(normalizedOption, normalizedUser);
            if (similarity >= 0.60)
            {
                return true;
            }
        }

        return false;
    }

    private static IEnumerable<string> SplitEnglishOptions(string english)
    {
        if (string.IsNullOrWhiteSpace(english))
        {
            return Array.Empty<string>();
        }

        return english
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(RemoveParentheses)
            .Select(s => s.Trim())
            .Where(s => !string.IsNullOrWhiteSpace(s));
    }

    private static string RemoveParentheses(string input)
    {
        var idx = input.IndexOf('(');
        return idx >= 0 ? input[..idx] : input;
    }

    private static string NormalizeGerman(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var lower = input.ToLowerInvariant()
            .Replace("ä", "a")
            .Replace("ö", "o")
            .Replace("ü", "u")
            .Replace("ß", "ss");

        return new string(lower.Where(char.IsLetterOrDigit).ToArray());
    }

    private static string NormalizeEnglish(string input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var lower = input.ToLowerInvariant()
            .Replace("ä", "a")
            .Replace("ö", "o")
            .Replace("ü", "u")
            .Replace("ß", "ss");

        return new string(lower.Where(char.IsLetterOrDigit).ToArray());
    }

    private static double Similarity(string s1, string s2)
    {
        if (string.IsNullOrEmpty(s1) && string.IsNullOrEmpty(s2))
            return 1.0;
        if (string.IsNullOrEmpty(s1) || string.IsNullOrEmpty(s2))
            return 0.0;

        var distance = LevenshteinDistance(s1, s2);
        var maxLen = Math.Max(s1.Length, s2.Length);
        return 1.0 - (double)distance / maxLen;
    }

    private static int LevenshteinDistance(string s, string t)
    {
        var n = s.Length;
        var m = t.Length;
        var d = new int[n + 1, m + 1];

        for (var i = 0; i <= n; i++) d[i, 0] = i;
        for (var j = 0; j <= m; j++) d[0, j] = j;

        for (var i = 1; i <= n; i++)
        {
            for (var j = 1; j <= m; j++)
            {
                var cost = s[i - 1] == t[j - 1] ? 0 : 1;

                d[i, j] = Math.Min(
                    Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1),
                    d[i - 1, j - 1] + cost);
            }
        }

        return d[n, m];
    }

    private async Task IncrementWordInsightAsync(PlayQuestion question, bool isCorrect)
    {
        var insight = await dbContext.WordInsights
            .FirstOrDefaultAsync(wi => wi.WordEntryId == question.WordEntryId);

        if (insight is null)
        {
            insight = new WordInsight
            {
                WordEntryId = question.WordEntryId
            };

            dbContext.WordInsights.Add(insight);
        }

        switch (question.QuestionType)
        {
            case QuestionType.GermanToEnglish:
                if (isCorrect) insight.RightGermanToEnglishCount++;
                else insight.WrongGermanToEnglishCount++;
                break;
            case QuestionType.EnglishToGerman:
                if (isCorrect) insight.RightEnglishToGermanCount++;
                else insight.WrongEnglishToGermanCount++;
                break;
            case QuestionType.PronunciationToGerman:
                if (isCorrect) insight.RightPronunciationToGermanCount++;
                else insight.WrongPronunciationToGermanCount++;
                break;
            case QuestionType.PronunciationToEnglish:
                if (isCorrect) insight.RightPronunciationToEnglishCount++;
                else insight.WrongPronunciationToEnglishCount++;
                break;
        }
    }
}


