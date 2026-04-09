using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

public record AddPostRequest (string Content);
public record PatchPostRequest (string Content);
public class ForumPost
{
    public static void MapPostEndpoints(WebApplication app)
    {
        app.MapGet("/posts/", async (ForumDBContext db) =>
        {
           var posts = await db.Posts.OrderByDescending(p=>p.CreatedAt).Select(p=> new
           {
               p.Id,p.Content,p.CreatedAt,p.Likes,p.AuthorId
           }).ToListAsync(); 
           return Results.Ok(posts);
        });
        app.MapGet("/posts/{id}", async (int id,ForumDBContext db) =>
        {
            var post = await db.Posts.FirstOrDefaultAsync(p=>p.Id==id);
            if(post==null) 
                return Results.NotFound();
            return Results.Ok(new {post.Id, post.Content, post.CreatedAt,post.Likes,post.AuthorId});
        });
        app.MapPost("/posts", [Authorize] async (AddPostRequest request, ForumDBContext db, HttpContext http) =>
        {
            var userId = http.User.FindFirst("id")?.Value;
            if(!int.TryParse(userId, out var authorId))
                return Results.Unauthorized();
            var post = new Post
            {
                Content = request.Content,
                AuthorId = authorId,
                CreatedAt = DateTime.UtcNow,
                Likes = 0
            };
            db.Add(post);
            await db.SaveChangesAsync();
            return Results.Created($"/posts/{post.Id}",post);
        });
        app.MapPatch("/posts/{id}", [Authorize]async (int id, PatchPostRequest request, ForumDBContext db, HttpContext http) =>
        {
            var userId = http.User.FindFirst("id")?.Value;
            if(!int.TryParse(userId, out var authorId))
                return Results.Unauthorized();
            var post = await db.Posts.FirstOrDefaultAsync(p => p.Id == id);
            if(post == null)
                return Results.NotFound();
            if(post.AuthorId != authorId)
                return Results.Forbid();
            post.Content = request.Content;
            await db.SaveChangesAsync();
            return Results.Ok($"post {post.Id} updated");
        });
        app.MapDelete("/posts/{id}", [Authorize] async (int id, ForumDBContext db, HttpContext http) =>
        {
            var userId = http.User.FindFirst("id")?.Value;
            if(!int.TryParse(userId, out var authorId))
                return Results.Unauthorized();
            var post = await db.Posts.FirstOrDefaultAsync(p=>p.Id==id);
            if(post==null)
                return Results.NotFound();
            if(post.AuthorId != authorId)
                return Results.Forbid();
            db.Posts.Remove(post);
            await db.SaveChangesAsync();
            return Results.Ok($"post {post.Id} deleted");
        });
    }   
}