using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;
using NammaKalugumalai.Api.Models;

namespace NammaKalugumalai.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PostsController : ControllerBase
    {
        private readonly IMongoCollection<Post> _posts;

        public PostsController(IMongoDatabase database)
        {
            _posts = database.GetCollection<Post>("Posts");
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            [FromQuery] string? search = null,
            [FromQuery] string? category = null,
            [FromQuery] bool? hasProductsOnly = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] string? sortBy = "newest",
            [FromQuery] int page = 1,
            [FromQuery] int limit = 10)
        {
            try
            {
                var builder = Builders<Post>.Filter;
                var filter = builder.Empty;

                // 1. Category Filter ("General" & "All" return all posts)
                if (!string.IsNullOrWhiteSpace(category) &&
                    !category.Equals("General", StringComparison.OrdinalIgnoreCase) &&
                    !category.Equals("All", StringComparison.OrdinalIgnoreCase))
                {
                    // Strips possessive 's at word boundaries (e.g., "Men's" -> "Men") without breaking "Fashion"
                    var normalizedCategory = Regex.Replace(category.Trim(), @"['’]s\b", "", RegexOptions.IgnoreCase).Trim();
                    var escapedCategory = Regex.Escape(normalizedCategory);
                    var catRegex = new BsonRegularExpression(escapedCategory, "i");

                    filter &= builder.Or(
                        builder.Regex(p => p.Category, catRegex),
                        builder.Regex(p => p.CategoryId, catRegex)
                    );
                }

                // 2. Search Filter
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var searchRegex = new BsonRegularExpression(search.Trim(), "i");
                    filter &= builder.Or(
                        builder.Regex(p => p.Title, searchRegex),
                        builder.Regex(p => p.TitleTamil, searchRegex),
                        builder.Regex(p => p.Caption, searchRegex),
                        builder.ElemMatch(p => p.Items, item => Regex.IsMatch(item.Name, search.Trim(), RegexOptions.IgnoreCase))
                    );
                }

                // 3. Products Only Filter
                if (hasProductsOnly == true)
                {
                    filter &= builder.SizeGt(p => p.Items, 0);
                }

                // 4. Max Price Filter
                if (maxPrice.HasValue && maxPrice.Value > 0)
                {
                    filter &= builder.ElemMatch(p => p.Items, item => item.Price <= maxPrice.Value);
                }

                // Sorting
                var sortBuilder = Builders<Post>.Sort;
                var sort = sortBy?.ToLower() switch
                {
                    "likes" => sortBuilder.Descending(p => p.LikesCount),
                    "oldest" => sortBuilder.Ascending(p => p.CreatedAt),
                    _ => sortBuilder.Descending(p => p.CreatedAt)
                };

                page = page < 1 ? 1 : page;
                limit = limit < 1 ? 10 : limit;
                var skip = (page - 1) * limit;

                var totalCount = await _posts.CountDocumentsAsync(filter);
                var items = await _posts.Find(filter)
                                        .Sort(sort)
                                        .Skip(skip)
                                        .Limit(limit)
                                        .ToListAsync() ?? new List<Post>();

                return Ok(new
                {
                    items,
                    totalCount,
                    page,
                    limit,
                    hasMore = (skip + items.Count) < totalCount
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error fetching posts", error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Post>> GetById(string id)
        {
            var post = await _posts.Find(x => x.Id == id).FirstOrDefaultAsync();
            if (post == null) return NotFound(new { message = "Post not found" });
            return Ok(post);
        }

        [HttpPost]
        public async Task<ActionResult<Post>> Create([FromBody] Post post)
        {
            if (string.IsNullOrWhiteSpace(post.Id))
            {
                post.Id = Guid.NewGuid().ToString();
            }

            post.CreatedAt = DateTime.UtcNow;
            post.LikesCount = 0;
            post.Items ??= new List<PostItem>();

            if (string.IsNullOrWhiteSpace(post.CategoryId) && !string.IsNullOrWhiteSpace(post.Category))
            {
                post.CategoryId = post.Category;
            }

            await _posts.InsertOneAsync(post);
            return CreatedAtAction(nameof(GetById), new { id = post.Id }, post);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(string id, [FromBody] Post updatedPost)
        {
            var existingPost = await _posts.Find(x => x.Id == id).FirstOrDefaultAsync();
            if (existingPost == null)
            {
                return NotFound(new { message = "Post not found" });
            }

            updatedPost.Id = id;
            updatedPost.CreatedAt = existingPost.CreatedAt;
            updatedPost.LikesCount = existingPost.LikesCount;
            updatedPost.Items ??= new List<PostItem>();

            if (string.IsNullOrWhiteSpace(updatedPost.CategoryId) && !string.IsNullOrWhiteSpace(updatedPost.Category))
            {
                updatedPost.CategoryId = updatedPost.Category;
            }

            var result = await _posts.ReplaceOneAsync(x => x.Id == id, updatedPost);
            if (result.MatchedCount == 0)
            {
                return NotFound(new { message = "Post not found" });
            }

            return Ok(new { success = true, post = updatedPost });
        }

        [HttpPost("{id}/like")]
        public async Task<IActionResult> Like(string id)
        {
            var filter = Builders<Post>.Filter.Eq(x => x.Id, id);
            var update = Builders<Post>.Update.Inc(x => x.LikesCount, 1);
            
            var updatedPost = await _posts.FindOneAndUpdateAsync(
                filter,
                update,
                new FindOneAndUpdateOptions<Post> { ReturnDocument = ReturnDocument.After }
            );

            if (updatedPost == null)
            {
                return NotFound(new { message = "Post not found" });
            }

            return Ok(new { success = true, likesCount = updatedPost.LikesCount });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(string id)
        {
            var result = await _posts.DeleteOneAsync(x => x.Id == id);
            if (result.DeletedCount == 0) return NotFound(new { message = "Post not found" });
            return Ok(new { success = true });
        }
    }
}