using BlitzDeutsch.Web.Data;
using BlitzDeutsch.Web.Models;
using BlitzDeutsch.Web.Services;
using BlitzDeutsch.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BlitzDeutsch.Web.Controllers;

[Authorize]
public class UploadController(
    IDocxImportService importService,
    IWebHostEnvironment env,
    ApplicationDbContext dbContext,
    ILogger<UploadController> logger) : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(IFormFile? file, CancellationToken cancellationToken)
    {
        Stream? streamToUse = null;

        if (file is not null && file.Length > 0)
        {
            streamToUse = file.OpenReadStream();
        }
        else
        {
            // Use default file from /upload folder (sibling of project folder)
            var solutionRoot = Directory.GetParent(env.ContentRootPath);
            if (solutionRoot is null)
            {
                ModelState.AddModelError(string.Empty, "Upload folder not found on server.");
                return View();
            }

            var defaultPath = Path.Combine(solutionRoot.FullName, "upload", "German_nn_voca.docx");
            if (!System.IO.File.Exists(defaultPath))
            {
                ModelState.AddModelError(string.Empty, "No file was uploaded and default test file is missing.");
                return View();
            }

            streamToUse = System.IO.File.OpenRead(defaultPath);
        }

        await using (streamToUse)
        {
            var result = await importService.ImportAsync(streamToUse!, cancellationToken);

            var vm = new UploadResultViewModel
            {
                TotalRows = result.TotalRows,
                InsertedRows = result.InsertedRows,
                DuplicateRows = result.DuplicateRows,
                FailedRows = result.FailedRows,
                FailedRowDescriptions = result.FailedRowDescriptions,
                DuplicateGermanWords = result.DuplicateGermanWords
            };

            return View("Result", vm);
        }
    }

    [HttpGet]
    public async Task<IActionResult> Entries(string? search, int page = 1, int pageSize = 20)
    {
        if (page < 1)
        {
            page = 1;
        }

        var query = dbContext.WordEntries.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(w =>
                w.German.ToLower().Contains(term) ||
                w.English.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();
        var totalPages = totalCount == 0 ? 1 : (int)Math.Ceiling(totalCount / (double)pageSize);
        if (page > totalPages)
        {
            page = totalPages;
        }

        var items = await query
            .OrderBy(w => w.German)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var vm = new WordEntryListViewModel
        {
            Items = items,
            PageIndex = page,
            TotalPages = totalPages,
            Search = search
        };

        return View(vm);
    }
}


