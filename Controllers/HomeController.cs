using HtmlAgilityPack;
using LinkP.Models;
using LinkP.Data;
using LinkP.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.IO;
using Microsoft.AspNetCore.Hosting; 

namespace LinkP.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        public HomeController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment; 
        }

        public async Task<IActionResult> Index()
        {
            var posts = await _context.Posts.OrderByDescending(p => p.Id).ToListAsync();
            return View(posts);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PostCreateViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                var post = new Post
                {
                    Content = viewModel.Content,
                    PreviewUrl = viewModel.PreviewUrl,
                    PreviewTitle = viewModel.PreviewTitle,
                    PreviewDescription = viewModel.PreviewDescription,
                    PreviewImageUrl = viewModel.PreviewImageUrl
                };

                _context.Posts.Add(post);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(viewModel);
        }

        [HttpPost]
        public async Task<JsonResult> FetchLinkPreview(string url)
        {
            var preview = new LinkPreviewViewModel { Url = url };

            try
            {
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
                {
                    throw new ArgumentException("Geçersiz URL formatý.");
                }

                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
                var response = await httpClient.GetAsync(uri);

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Siteye ulaþýlamadý. Kod: {response.StatusCode}");
                }

                var html = await response.Content.ReadAsStringAsync();
                var doc = new HtmlDocument();
                doc.LoadHtml(html);

                preview.Title = GetMetaTagValue(doc, "og:title") ?? doc.DocumentNode.SelectSingleNode("//title")?.InnerText;
                preview.Description = GetMetaTagValue(doc, "og:description") ?? GetMetaTagValue(doc, "description", "name");
                preview.SiteName = GetMetaTagValue(doc, "og:site_name");

                string? originalImageUrl = GetMetaTagValue(doc, "og:image");
                if (!string.IsNullOrEmpty(originalImageUrl))
                {
                    if (!originalImageUrl.StartsWith("http"))
                    {
                        originalImageUrl = new Uri(uri, originalImageUrl).AbsoluteUri;
                    }

                    preview.ImageUrl = await DownloadImageAndGetLocalPathAsync(originalImageUrl);
                }

                if (string.IsNullOrEmpty(preview.ImageUrl))
                {
                    var faviconUrl = GetFaviconUrl(doc, uri);
                    if (!string.IsNullOrEmpty(faviconUrl))
                    {
                        preview.ImageUrl = await DownloadImageAndGetLocalPathAsync(faviconUrl);
                    }
                }

                preview.IsSuccess = true;
            }
            catch (Exception ex)
            {
                preview.IsSuccess = false;
                preview.ErrorMessage = "Önizleme alýnamadý: " + ex.Message;
            }

            return Json(preview);
        }
        private string? GetFaviconUrl(HtmlDocument doc, Uri baseUri)
        {
            var node = doc.DocumentNode.SelectSingleNode("//link[@rel='icon']");
            if (node == null)
            {
                node = doc.DocumentNode.SelectSingleNode("//link[@rel='shortcut icon']");
            }

            string? faviconHref = node?.GetAttributeValue("href", null);

            if (string.IsNullOrEmpty(faviconHref))
            {
                
                faviconHref = "/favicon.ico";
            }

            if (!faviconHref.StartsWith("http"))
            {
                return new Uri(baseUri, faviconHref).AbsoluteUri;
            }

            return faviconHref;
        }

        private async Task<string?> DownloadImageAndGetLocalPathAsync(string imageUrl)
        {
            if (string.IsNullOrEmpty(imageUrl))
            {
                return null;
            }

            try
            {
                using var httpClient = new HttpClient();

               
                httpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/108.0.0.0 Safari/537.36");

                
                var uri = new Uri(imageUrl);
                httpClient.DefaultRequestHeaders.Referrer = new Uri(uri.Scheme + "://" + uri.Host);

                httpClient.DefaultRequestHeaders.Accept.ParseAdd("image/avif,image/webp,image/apng,image/svg+xml,image/*,*/*;q=0.8");
                httpClient.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en-US,en;q=0.9");

                var imageBytes = await httpClient.GetByteArrayAsync(imageUrl);

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uri.AbsolutePath)}";
                if (string.IsNullOrEmpty(Path.GetExtension(uri.AbsolutePath)))
                {
                    
                    fileName = $"{Guid.NewGuid()}.jpg";
                }

                var directoryPath = Path.Combine(_webHostEnvironment.WebRootPath, "link-images");

                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                }

                var filePath = Path.Combine(directoryPath, fileName);

                await System.IO.File.WriteAllBytesAsync(filePath, imageBytes);

                return $"/link-images/{fileName}";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Resim indirilirken hata oluþtu: {imageUrl} - Hata: {ex.Message}");
                return null;
            }
        }

        private string? GetMetaTagValue(HtmlDocument doc, string property, string attribute = "property")
        {
            return doc.DocumentNode.SelectSingleNode($"//meta[@{attribute}='{property}']")
                      ?.GetAttributeValue("content", null);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }

}
