using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Week5.Data;
using Week5.Models;
using SkiaSharp;
namespace Week5.Controllers;
[Authorize]
public class StudentsController(AppDbContext db, IWebHostEnvironment env, IConfiguration config, ILogger<StudentsController> logger) : Controller {
 private string UploadDirectory => config["Storage:Uploads"] ?? Path.Combine(env.ContentRootPath, "uploads");
 public async Task<IActionResult> Index(string? searchString, int pageNumber=1) {
  var query=db.Students.AsNoTracking();
  searchString=searchString?.Trim() ?? "";
  if(searchString.Length>0) query=query.Where(s=>s.FirstName.Contains(searchString)||s.LastName.Contains(searchString)||s.Specialty.Contains(searchString));
  const int pageSize=5;
  var total=await query.CountAsync(); var pages=(int)Math.Ceiling(total/(double)pageSize);
  pageNumber=Math.Clamp(pageNumber,1,Math.Max(1,pages));
  var students=await query.OrderBy(s=>s.Id).Skip((pageNumber-1)*pageSize).Take(pageSize).ToListAsync();
  return View(new StudentListViewModel(students,searchString,pageNumber,pages));
 }
 [Authorize(Roles="Admin"), HttpGet] public IActionResult Create()=>View(new Student());
 [Authorize(Roles="Admin"), HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(4*1024*1024)]
 public async Task<IActionResult> Create([Bind("FirstName,LastName,Specialty")] Student student,IFormFile? file) {
  if(!ModelState.IsValid) return View(student);
  string? saved=null;
  if(file!=null) {
   var ext=Path.GetExtension(file.FileName).ToLowerInvariant();
   if(file.Length>2*1024*1024 || file.Length==0) ModelState.AddModelError("file","Размер файла должен быть от 1 байта до 2 МБ.");
   else if(ext is not (".jpg" or ".jpeg" or ".png") || file.ContentType!=(ext==".png"?"image/png":"image/jpeg")) ModelState.AddModelError("file","Разрешены только JPEG и PNG.");
   else {
    try {
     using var stream = file.OpenReadStream();
     using var codec = SKCodec.Create(stream);
     var format = ext == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg;
     if (codec is null || codec.EncodedFormat != format)
         throw new InvalidDataException();

     var width = codec.Info.Width;
     var height = codec.Info.Height;
     if (width <= 0 || height <= 0 || (long)width * height > 16_000_000)
         throw new InvalidDataException();

     var info = new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul);
     using var bitmap = new SKBitmap(info);
     if (codec.GetPixels(info, bitmap.GetPixels()) != SKCodecResult.Success)
         throw new InvalidDataException();

     using var image = SKImage.FromBitmap(bitmap);
     using var encoded = image.Encode(format, 90) ?? throw new InvalidDataException();
     Directory.CreateDirectory(UploadDirectory);
     var name = Guid.NewGuid().ToString("N") + (ext == ".png" ? ".png" : ".jpg");
     var path = Path.Combine(UploadDirectory, name);
     using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
     {
         saved = path;
         encoded.SaveTo(output);
     }
     student.ProfileImagePath="uploads/"+name;
    } catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or InvalidDataException or NotSupportedException) {
     if(saved!=null && System.IO.File.Exists(saved)) System.IO.File.Delete(saved);
     ModelState.AddModelError("file","Не удалось обработать изображение JPEG или PNG.");
    }
   }
  }
  if(!ModelState.IsValid) return View(student);
  db.Students.Add(student);
  try { await db.SaveChangesAsync(); } catch(DbUpdateException) { if(saved!=null) System.IO.File.Delete(saved); ModelState.AddModelError("","Не удалось сохранить студента."); return View(student); }
  return RedirectToAction(nameof(Index));
 }
 public async Task<IActionResult> Details(int id) { var s=await db.Students.AsNoTracking().FirstOrDefaultAsync(x=>x.Id==id); return s==null?NotFound():View(s); }
 public async Task<IActionResult> Avatar(int id) {
  var path=await db.Students.Where(s=>s.Id==id).Select(s=>s.ProfileImagePath).FirstOrDefaultAsync();
  if(path==null) return NotFound(); var name=Path.GetFileName(path); var ext=Path.GetExtension(name);
  if(ext is not (".png" or ".jpg") || !Guid.TryParseExact(Path.GetFileNameWithoutExtension(name),"N",out _)) return NotFound();
  var full=Path.Combine(UploadDirectory,name); if(!System.IO.File.Exists(full)) return NotFound();
  Response.Headers["X-Content-Type-Options"]="nosniff"; return PhysicalFile(full,ext==".png"?"image/png":"image/jpeg");
 }
    [Authorize(Roles = "Admin"), HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(s => s.Id == id);
        return student is null ? NotFound() : View(student);
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("FirstName,LastName,Specialty")] Student input)
    {
        var student = await db.Students.FindAsync(id);
        if (student is null) return NotFound();
        input.Id = id;
        if (!ModelState.IsValid) return View(input);
        student.FirstName = input.FirstName;
        student.LastName = input.LastName;
        student.Specialty = input.Specialty;
        await db.SaveChangesAsync();
        logger.LogInformation("Updated student {StudentId}", id);
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var student = await db.Students.FindAsync(id);
        if (student is null) return NotFound();
        db.Students.Remove(student);
        await db.SaveChangesAsync();
        if (student.ProfileImagePath is not null)
        {
            var name = Path.GetFileName(student.ProfileImagePath);
            if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _) &&
                Path.GetExtension(name) is (".png" or ".jpg"))
            {
                try { System.IO.File.Delete(Path.Combine(UploadDirectory, name)); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                { logger.LogWarning(ex, "Avatar cleanup failed for student {StudentId}", id); }
            }
        }
        logger.LogInformation("Deleted student {StudentId}", id);
        return RedirectToAction(nameof(Index));
    }
}
