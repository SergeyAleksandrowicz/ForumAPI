using Microsoft.AspNetCore.Authorization;

public record AddPostRequest (string Content);

public class ForumPost
{
    public static void MapPostEndpoints(WebApplication app)
    {
        app.MapGet("/posts/{id}", ()=>{});
        app.MapPost("/posts", [Authorize] (AddPostRequest request, ForumDBContext db, HttpContext http) =>
        {
            var userId = http.User.FindFirst("id")?.Value;
            
        });
        app.MapPut("/posts/{id}", ()=>{});
        app.MapPatch("/posts/{id}", ()=>{});
        app.MapDelete("/posts/{id}", ()=>{});
    }
}