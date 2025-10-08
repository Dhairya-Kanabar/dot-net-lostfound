using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using LostAndFoundSystem.Models;

namespace LostAndFoundSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories { get; set; }
    public DbSet<LostItem> LostItems { get; set; }
    public DbSet<FoundItem> FoundItems { get; set; }
    public DbSet<Claim> Claims { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Seed Categories
        builder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Electronics", Description = "Mobile phones, laptops, tablets, etc." },
            new Category { Id = 2, Name = "Documents", Description = "ID cards, certificates, notebooks, etc." },
            new Category { Id = 3, Name = "Bags", Description = "Backpacks, handbags, wallets, etc." },
            new Category { Id = 4, Name = "Clothing", Description = "Jackets, scarves, hats, etc." },
            new Category { Id = 5, Name = "Accessories", Description = "Watches, jewelry, glasses, etc." },
            new Category { Id = 6, Name = "Books", Description = "Textbooks, novels, notebooks, etc." },
            new Category { Id = 7, Name = "Keys", Description = "House keys, car keys, etc." },
            new Category { Id = 8, Name = "Other", Description = "Other items not listed above" }
        );
    }
}
