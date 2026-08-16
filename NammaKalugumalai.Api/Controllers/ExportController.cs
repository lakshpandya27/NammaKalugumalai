using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using NammaKalugumalai.Api.Models;

namespace NammaKalugumalai.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExportController : ControllerBase
{
    private readonly IMongoCollection<Post> _postsCollection;
    private readonly IMongoCollection<Product> _productsCollection;
    private readonly IMongoCollection<Category> _categoriesCollection;

    public ExportController(IMongoDatabase database)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        _postsCollection = database.GetCollection<Post>("Posts");
        _productsCollection = database.GetCollection<Product>("Products");
        _categoriesCollection = database.GetCollection<Category>("Categories");
    }

    private void StyleHeaderRow(ExcelRange range)
    {
        range.Style.Font.Bold = true;
        range.Style.Font.Color.SetColor(Color.White);
        range.Style.Fill.PatternType = ExcelFillStyle.Solid;
        range.Style.Fill.BackgroundColor.SetColor(Color.FromArgb(33, 37, 41));
        range.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
    }

    [HttpGet("posts")]
    public async Task<IActionResult> ExportPosts()
    {
        var posts = await _postsCollection.Find(_ => true).ToListAsync();
        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("All_Posts");

        string[] headers = new[] { "Post ID", "Title (EN)", "Title (TA)", "Category", "Caption", "Media URL", "Created Date (UTC)" };
        for (int i = 0; i < headers.Length; i++) ws.Cells[1, i + 1].Value = headers[i];
        StyleHeaderRow(ws.Cells[1, 1, 1, headers.Length]);

        int row = 2;
        foreach (var p in posts)
        {
            ws.Cells[row, 1].Value = p.Id;
            ws.Cells[row, 2].Value = p.Title;
            ws.Cells[row, 3].Value = p.TitleTamil;
            ws.Cells[row, 4].Value = p.Category ?? p.CategoryId;
            ws.Cells[row, 5].Value = p.Caption;
            ws.Cells[row, 6].Value = p.MediaUrl;
            ws.Cells[row, 7].Value = p.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss");
            row++;
        }

        if (ws.Dimension != null) ws.Cells[ws.Dimension.Address].AutoFitColumns();
        var fileBytes = await package.GetAsByteArrayAsync();
        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "All_Posts_Complete.xlsx");
    }

    [HttpGet("categories")]
    public async Task<IActionResult> ExportCategories()
    {
        var categories = await _categoriesCollection.Find(_ => true).ToListAsync();
        using var package = new ExcelPackage();
        var ws = package.Workbook.Worksheets.Add("All_Categories");

        string[] headers = new[] { "Category ID", "Name (EN)", "Name (TA)", "Icon" };
        for (int i = 0; i < headers.Length; i++) ws.Cells[1, i + 1].Value = headers[i];
        StyleHeaderRow(ws.Cells[1, 1, 1, headers.Length]);

        int row = 2;
        foreach (var c in categories)
        {
            ws.Cells[row, 1].Value = c.Id;
            ws.Cells[row, 2].Value = c.Name;
            ws.Cells[row, 3].Value = c.NameTamil;
            ws.Cells[row, 4].Value = c.Icon;
            row++;
        }

        if (ws.Dimension != null) ws.Cells[ws.Dimension.Address].AutoFitColumns();
        var fileBytes = await package.GetAsByteArrayAsync();
        return File(fileBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "All_Categories_Complete.xlsx");
    }
}