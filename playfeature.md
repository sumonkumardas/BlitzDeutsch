Extend the existing ASP.NET Core MVC app (with login, .docx upload to SQLite, WordEntry table) by adding a Play feature with the following exact behavior, including paging, fuzzy answer checking, progress feedback, and cleanup.

1. Play Page & Routing

Add a PlayController with these actions:

GET /Play/Index – main Play page.

POST /Play/Start – start a new play session and return the first page of questions.

POST /Play/NextPage – load the next page of questions.

POST /Play/SubmitAnswer – validate a single answer via AJAX.

POST /Play/SkipSession – handle Skip behavior for the first page only.

POST /Play/Finish (or equivalent) – finalize and show summary for the last page.

All actions must be [Authorize].

2. Play Session & Question Rules
2.1 Play Session Basics

When user starts playing (Play/Start):

Create a new PlaySession record (see DB section).

Associate it with the current logged-in UserId.

Initialize:

RightAnswerCount = 0

WrongAnswerCount = 0

CreatedDate = now

PageSize = 10 questions per page.

MaxQuestions is dynamic:

MaxQuestions = total number of WordEntry rows where German starts with the chosen random alphabet letter (case-insensitive).

So:

If the letter is B, then all words with German starting with B are included.

No artificial limit like 15; use all available words for that letter.

Total pages = ceil(MaxQuestions / 10).

Store in server-side state:

PlaySessionId

MaxQuestions

Current PageNumber (1-based)

2.2 Random Alphabet & Word Selection

At the start of a session:

Choose a random letter from 'a' to 'z'.

Query WordEntry where German starts with that letter, case-insensitive.

If no words exist for that letter, pick another random letter until at least one result exists.

Let wordList = all distinct WordEntry rows that match.

Set PlaySession.MaxQuestions = wordList.Count.

2.3 Shuffling & Question Types

Shuffle wordList so words appear in random order.

For each word in wordList, create exactly one question, with a random QuestionType selected from:

German → English

Show WordEntry.German, answer must be English meaning.

English → German

Show WordEntry.English, answer must be German word.

Pronunciation → German

Show WordEntry.Pronunciation, answer must be German word.

Pronunciation → English

Show WordEntry.Pronunciation, answer must be English meaning.

Each question gets:

PlaySessionId

WordEntryId

QuestionType

QuestionNumber (1..MaxQuestions) based on the shuffled order

Use a PlayQuestion table (see DB).

3. Paging – 10 Questions Per Page

PageSize = 10.

Page 1: QuestionNumber 1–10

Page 2: 11–20

...

Last page: remaining questions (could be < 10).

Buttons:

On non-last pages → show Next button.

On last page → show Finish button instead of Next.

Navigation rules (Next/Finish):

Prevent navigation if there are any unanswered questions on the current page.

“Unanswered” = question on this page with IsAnswered = false.

Implemented as:

Client-side: disable Next/Finish until all questions on that page are answered OR

On submit of Next/Finish: server checks if all PlayQuestion for that page are IsAnswered = true, otherwise return a validation error and do not change the page.

Only when all questions on the current page are answered:

Next → load next page.

Finish → finalize and show summary.

4. Skip Button (First Page Only)

On Page 1 only:

Show a Skip button.

When Skip is clicked:

Discard current PlaySession (do not use its stats).

Create a new PlaySession:

Choose a new random letter.

Collect all words for that letter.

Set new MaxQuestions to word count.

Shuffle words and assign question types again.

Reload Page 1 with the new session’s first 10 questions.

On Page 2 or later:

Skip button is not shown.

5. Question UI Layout & Interaction

On each page, display up to 10 questions, each in one horizontal line:

[Question text] [Answer textbox] [Right/Wrong icon placeholder]

For each question row:

Show:

Question number (e.g., 1.).

Question text (German / English / Pronunciation).

Textbox for user answer.

Icon area (✅ for correct, ❌ for wrong).

Answer flow:

When user blurs (leaves) the textbox or presses Enter:

Send AJAX to Play/SubmitAnswer with:

PlaySessionId

PlayQuestionId

WordEntryId

QuestionType

UserAnswer

Backend returns JSON:

isCorrect (true/false)

Updated RightAnswerCount

Updated WrongAnswerCount

UI:

Show ✅ if correct, ❌ if wrong next to that question.

Disable textbox so it cannot be edited again.

Update progress bar (see 6.1).

A question can be answered only once:

Backend enforces this via PlayQuestion.IsAnswered.

If user leaves some answers blank and tries Next/Finish:

Navigation is blocked (per navigation rule above).

6. Answer Checking Rules (Fuzzy Matching)
6.1 Normalization & Similarity

Implement helper functions to:

Convert strings to lowercase.

German diacritics:

Replace: ä→a, ö→o, ü→u, Ä→A, Ö→O, Ü→U, ß→ss.

Ignore special characters:

Remove spaces, hyphens (-), punctuation (.,;:!?'" etc.), and other non-alphanumeric characters.

Similarity:

Use a character-based similarity algorithm (e.g. Levenshtein ratio or similar).

Compute ratio from 0–1.

If similarity ≥ 0.60 (60%), treat as correct.

6.2 German Answers

Applies to question types:

English → German

Pronunciation → German

Validation:

Take expected German = WordEntry.German.

Normalize expected and user answer:

lowercase

diacritic replacements

strip spaces, hyphens, punctuation

Compute similarity.

If similarity ≥ 60% → correct, else wrong.

Examples:

Expected: Türkisch

Accept Turkish, Turkisch, türkisch, etc., if similarity ≥ 60%.

Expected: Guten

guten → correct.

gten may be correct if similarity ≥ 60%.

6.3 English Answers

Applies to:

German → English

Pronunciation → English

English field can include text like good (greeting) or Turkish/türkisch.

Normalization:

Start with English string from DB.

Remove anything inside parentheses for comparison:

good (greeting) → good.

Split on slashes / to support multiple variants:

Turkish/türkisch → ["Turkish", "türkisch"].

For each option:

Strip parentheses content.

Trim whitespace.

Lowercase.

Remove spaces and punctuation.

Normalize user answer similarly:

Lowercase, remove spaces and punctuation.

For each option:

Compute similarity.

If any option has similarity ≥ 60%, answer is correct.

Examples:

DB: good (greeting)

Base: good.

Accept good (ignoring case, whitespace).

DB: Turkish/türkisch

Options: Turkish, türkisch.

Accept turkish, Turkish, türkisch, turkisch, etc. if similarity ≥ 60%.

6.4 Right/Wrong Tracking

On each evaluated answer (non-skipped):

If correct:

Set PlayQuestion.IsAnswered = true, IsCorrect = true.

Increment PlaySession.RightAnswerCount.

If wrong:

Set PlayQuestion.IsAnswered = true, IsCorrect = false.

Increment PlaySession.WrongAnswerCount.

Update WordInsight counts by QuestionType (see DB).

6.1 Progress Feedback (New Requirement)

On each page:

Show textual progress in the format:

Question X–Y of Z

X = first question number on this page (e.g., 11).

Y = last question number on this page (e.g., 20), or MaxQuestions if on last page.

Z = MaxQuestions (total questions for the session).

Show a progress bar based on % of questions answered, not just visited.

Percentage = (number of PlayQuestion with IsAnswered = true for this PlaySession) / MaxQuestions * 100.

Update the progress bar every time an answer is submitted (correct or wrong).

Handling Unanswered Fields on Next/Finish (block navigation):

Next/Finish buttons must be disabled while any question on the current page has IsAnswered = false.

Alternatively, on click:

Check on server: if any question on this page has IsAnswered = false, return an error message and do not change page.

This ensures no unanswered questions remain on a page before moving forward.

7. Database Design
7.1 PlaySession

Tracks overall play metrics.

Columns:

Id (PK)

UserId (FK to ApplicationUser)

RightAnswerCount (int)

WrongAnswerCount (int)

CreatedDate (datetime)

MaxQuestions (int) – set to count of words for chosen letter.

7.2 WordInsight (Per-Word Error Tracking)

Tracks incorrect answers per word and question type.

Columns:

Id (PK)

WordEntryId (FK)

WrongGermanToEnglishCount (int)

WrongEnglishToGermanCount (int)

WrongPronunciationToGermanCount (int)

WrongPronunciationToEnglishCount (int)

On wrong answer:

If QuestionType = German → English → increment WrongGermanToEnglishCount.

If QuestionType = English → German → increment WrongEnglishToGermanCount.

If QuestionType = Pronunciation → German → increment WrongPronunciationToGermanCount.

If QuestionType = Pronunciation → English → increment WrongPronunciationToEnglishCount.

Create a row if not present for that WordEntryId.

7.3 PlayQuestion (Temporary Per-Session Questions)

Defines questions and tracks their state.

Columns:

Id (PK, PlayQuestionId)

PlaySessionId (FK)

WordEntryId (FK)

QuestionType

QuestionNumber (int, 1..MaxQuestions, based on shuffled order)

IsAnswered (bool)

IsCorrect (bool?)

Use QuestionNumber + PageSize=10 to determine which questions to display on each page.

Cleanup Requirement:

After Finish:

Once summary is displayed, delete all PlayQuestion rows for that PlaySessionId to avoid DB size growth.

PlaySession and WordInsight remain.

8. Summary View (Finish)

On final page’s Finish:

Only allowed if all question on that page are answered.

Show summary:

TotalQuestions = MaxQuestions

RightAnswerCount

WrongAnswerCount

Accuracy %.

After summary is rendered:

Delete all PlayQuestion rows where PlaySessionId = current session.

Optionally clear any session variables used by Play.

9. Implementation Expectations

Implement:

PlayController with:

Index, Start, NextPage, SubmitAnswer, SkipSession, Finish.

EF Core entities + DbSet<>:

PlaySession

WordInsight

PlayQuestion

Logic for:

Random letter selection.

Fetching all words for that letter.

Setting MaxQuestions to count of those words.

Shuffling words and assigning random question types.

Paging by 10.

Fuzzy answer logic (60% similarity).

Updating PlaySession and WordInsight.

Enforcing single answer per question.

Blocking navigation if any question on page is unanswered.

Cleaning up PlayQuestion after Finish.

Views:

Play view: 10 questions per page, each row = question + textbox + icon.

Progress display: “Question X–Y of Z” + progress bar (answered%).

Buttons: Next / Finish, Skip (first page only).

Summary view.

JavaScript:

AJAX calls for SubmitAnswer.

Update icons, disable textboxes.

Update progress bar.

Handle Next / Finish / Skip with navigation rules.

Use this specification as the single source of truth for implementing the Play feature, including progress feedback and strict handling of unanswered questions.