using Microsoft.EntityFrameworkCore;

public class ForumDBContext : DbContext
{
    public ForumDBContext(DbContextOptions<ForumDBContext> options) : base(options)
    {
        
    }
    public DbSet<User> Users { get; set; }
    public DbSet<Post> Posts {get; set;}
}