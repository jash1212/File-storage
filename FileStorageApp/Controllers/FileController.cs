using Microsoft.AspNetCore.Mvc;
using FileStorageApp.Data;
using FileStorageApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;

namespace FileStorageApp.Controllers
{
    [Authorize]
    public class FileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public FileController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

       
        public async Task<IActionResult> Index(
            string search,
            string fileType,
            DateTime? date,
            string sort,
            int? folderId)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier) ?? "";

            var folders = await _context.Folders
                .Where(f => f.UserId == userId)
                .ToListAsync();

            var files = _context.Files
                .Where(f =>
                    f.UserId == userId &&
                    f.FolderId == folderId)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
                files = files.Where(
                    f => f.FileName.Contains(search));

            if (!string.IsNullOrEmpty(fileType))
                files = files.Where(
                    f => f.FileType == fileType);

            if (date != null)
                files = files.Where(
                    f => f.UploadDate.Date ==
                         date.Value.Date);

            files = sort switch
            {
                "name" => files.OrderBy(
                    f => f.FileName),

                "size" => files.OrderByDescending(
                    f => f.FileSize),

                "date" => files.OrderByDescending(
                    f => f.UploadDate),

                _ => files
            };

            ViewBag.Folders = folders;
            ViewBag.FolderId = folderId;
            ViewBag.TotalFiles =
                await files.CountAsync();

            return View(
                await files.ToListAsync());
        }

       
        public IActionResult Upload()
        {
            return View();
        }

       
        [HttpPost]
        public async Task<IActionResult> Upload(
            List<IFormFile> files,
            int? folderId)
        {
            if (files == null ||
                files.Count == 0)
                return BadRequest();

            string[] allowed =
{
    ".jpg",
    ".png",
    ".jpeg",
    ".pdf",
    ".docx",
    ".txt",
    ".mp4",
    ".mp3",
    ".zip",
    ".rar",
    ".xlsx",
    ".pptx",
    ".json",
    ".csv"
};

            var path =
                Path.Combine(
                    _environment.WebRootPath,
                    "uploads");

            if (!Directory.Exists(path))
                Directory.CreateDirectory(path);

            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier) ?? "";

            foreach (var file in files)
            {
                var ext =
                    Path.GetExtension(
                        file.FileName)
                        .ToLower();

                if (!allowed.Contains(ext))
                    continue;

                var name =
                    Guid.NewGuid() + ext;

                var filePath =
                    Path.Combine(
                        path,
                        name);

                using var stream =
                    new FileStream(
                        filePath,
                        FileMode.Create);

                await file.CopyToAsync(
                    stream);

                _context.Files.Add(
                    new FileRecord
                    {
                        FileName = file.FileName,
                        FilePath =
                            "/uploads/" + name,
                        FileSize =
                            file.Length,
                        FileType = ext,
                        UploadDate =
                            DateTime.Now,
                        UserId = userId,
                        FolderId =
                            folderId
                    });
            }

            await _context.SaveChangesAsync();

            return Ok();
        }

     
        public async Task<IActionResult>
            Download(int id)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier) ?? "";

            var file =
                await _context.Files
                .FirstOrDefaultAsync(
                    f => f.Id == id &&
                         f.UserId == userId);

            if (file == null)
                return NotFound();

            var path =
                Path.Combine(
                    _environment.WebRootPath,
                    file.FilePath
                    .TrimStart('/'));

            var memory =
                new MemoryStream();

            using var stream =
                new FileStream(
                    path,
                    FileMode.Open);

            await stream.CopyToAsync(
                memory);

            memory.Position = 0;

            return File(
                memory,
                "application/octet-stream",
                file.FileName);
        }


        public async Task<IActionResult>
            Delete(int id)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier) ?? "";

            var file =
                await _context.Files
                .FirstOrDefaultAsync(
                    f => f.Id == id &&
                         f.UserId == userId);

            if (file != null)
            {
                var path =
                    Path.Combine(
                        _environment.WebRootPath,
                        file.FilePath
                        .TrimStart('/'));

                if (System.IO.File.Exists(path))
                    System.IO.File.Delete(path);

                _context.Files.Remove(file);

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                "Index");
        }


        [HttpPost]
        public async Task<IActionResult>
            Rename(int id,
            string newName)
        {
            var userId =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier) ?? "";

            var file =
                await _context.Files
                .FirstOrDefaultAsync(
                    f => f.Id == id &&
                         f.UserId == userId);

            if (file != null)
            {
                var ext =
                    Path.GetExtension(
                        file.FileName);

                file.FileName =
                    newName + ext;

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                "Index");
        }

     
        [HttpPost]
public async Task<IActionResult> CreateFolder(string folderName)
{
    var userId =
        User.FindFirstValue(
            ClaimTypes.NameIdentifier) ?? "";

    if (string.IsNullOrWhiteSpace(folderName))
    {
        return RedirectToAction("Index");
    }

    Folder folder = new Folder
    {
        FolderName = folderName,
        UserId = userId,
        CreatedDate = DateTime.Now
    };

    _context.Folders.Add(folder);

    await _context.SaveChangesAsync();

    return RedirectToAction("Index");
}

   
        public async Task<IActionResult>
            DeleteFolder(int id)
        {
            var folder =
                await _context.Folders
                .Include(f => f.Files)
                .FirstOrDefaultAsync(
                    f => f.Id == id);

            if (folder != null)
            {
                if (folder.Files != null)
                    _context.Files
                        .RemoveRange(
                            folder.Files);

                _context.Folders
                    .Remove(folder);

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                "Index");
        }


        [HttpPost]
        public async Task<IActionResult>
            RenameFolder(
            int id,
            string newName)
        {
            var folder =
                await _context.Folders
                .FindAsync(id);

            if (folder != null)
            {
                folder.FolderName =
                    newName;

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(
                "Index");
        }
    }
}