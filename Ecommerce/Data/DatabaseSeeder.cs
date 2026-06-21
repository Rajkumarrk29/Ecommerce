using Ecommerce.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        await EnsureOrderTablesAsync(db);

        if (!await db.Users.AnyAsync())
        {
            var hasher = new PasswordHasher<ApplicationUser>();
            var admin = new ApplicationUser
            {
                FullName = "Store Admin",
                Email = "admin@stylecart.local",
                PasswordHash = string.Empty,
                Role = "Admin"
            };
            admin.PasswordHash = hasher.HashPassword(admin, "Admin@12345");
            db.Users.Add(admin);
        }

        var products = new[]
        {
            Product("Astra Linen Summer Dress", "Women", "Astra Atelier", "S / M / L", "Sage", 2499, 3299, 36, "Breathable linen blend dress with a structured waist, hidden side zip, and soft day-to-evening drape.", "/images/photos/girl-casual.jpg"),
            Product("Noir Evening Midi Dress", "Women", "Velvet Row", "XS / S / M", "Black", 3999, 4599, 18, "Minimal black midi dress with a refined neckline, smooth lining, and tailored silhouette for formal evenings.", "/images/photos/kid-floral.jpg"),
            Product("Ivory Cotton Shirt Dress", "Women", "North Loom", "M / L / XL", "Ivory", 2199, null, 42, "Crisp cotton shirt dress with utility pockets, adjustable belt, and relaxed tailoring for daily wear.", "/images/photos/girl-casual.jpg"),
            Product("Indigo Fit Denim Dress", "Women", "Threadsmith", "S / M / L / XL", "Indigo", 2899, 3499, 25, "Stretch denim dress built with durable seams, shaped panels, and a polished casual finish.", "/images/photos/boy-group.jpg"),
            Product("Rose Pleated Occasion Dress", "Women", "Mira Studio", "XS / S / M / L", "Dusty Rose", 4599, null, 14, "Pleated occasion dress with flowing movement, lined bodice, and elegant sleeve detailing.", "/images/photos/kid-floral.jpg"),
            Product("Emerald Wrap Dress", "Women", "Urban Loom", "S / M / L", "Emerald", 3199, 3799, 22, "Soft wrap dress with secure inner tie, flattering V neck, and wrinkle-resistant fabric.", "/images/photos/girl-casual.jpg"),
            Product("Banarasi Festive Saree", "Girls", "Kanchi Kids", "8Y / 10Y / 12Y", "Maroon Gold", 2799, 3499, 20, "Lightweight festive saree set for girls with soft lining, ready pleats, and matching blouse piece.", "/images/photos/girl-saree.jpg"),
            Product("Peacock Chudidar Set", "Girls", "Little Mayura", "6Y / 8Y / 10Y / 12Y", "Peacock Blue", 1899, 2399, 34, "Comfortable chudidar set with embroidered yoke, soft dupatta, and easy-care cotton blend fabric.", "/images/photos/girl-saree.jpg"),
            Product("Rose Cotton Kids Frock", "Girls", "Tiny Loom", "4Y / 6Y / 8Y", "Rose Pink", 1299, 1699, 45, "Everyday cotton frock for girls with breathable fabric, gathered waist, and gentle skin-friendly seams.", "/images/photos/kid-floral.jpg"),
            Product("Denim Explorer Shirt", "Boys", "Junior Trail", "5Y / 7Y / 9Y / 11Y", "Denim Blue", 1199, 1499, 40, "Durable boys denim shirt with snap buttons, reinforced stitching, and a relaxed play-ready fit.", "/images/photos/boy-kurta.jpg"),
            Product("Smart Kurta Pajama Set", "Boys", "Aangan Kids", "6Y / 8Y / 10Y / 12Y", "Cream", 1699, 2199, 28, "Festive boys kurta pajama set with breathable cotton silk fabric and neat collar detailing.", "/images/photos/boy-festive.jpg"),
            Product("Kids Weekend Co-ord Set", "Kids", "Playstreet", "3Y / 5Y / 7Y / 9Y", "Mint", 999, 1299, 52, "Soft kids co-ord set for daily wear with stretch waistband, easy washing, and all-day comfort.", "/images/photos/boy-group.jpg")
        };

        foreach (var product in products)
        {
            var existing = await db.Products.SingleOrDefaultAsync(x => x.Name == product.Name);
            if (existing is null)
            {
                db.Products.Add(product);
                continue;
            }

            existing.Category = product.Category;
            existing.ImageUrl = product.ImageUrl;
        }

        await db.SaveChangesAsync();
    }

    private static Product Product(string name, string category, string brand, string size, string color, decimal price, decimal? compareAt, int stock, string description, string imageUrl)
    {
        return new Product
        {
            Name = name,
            Category = category,
            Brand = brand,
            Size = size,
            Color = color,
            Description = description,
            ImageUrl = imageUrl,
            Price = price,
            CompareAtPrice = compareAt,
            StockQuantity = stock
        };
    }

    private static async Task EnsureOrderTablesAsync(AppDbContext db)
    {
        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "Orders" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_Orders" PRIMARY KEY AUTOINCREMENT,
                "UserId" INTEGER NOT NULL,
                "FullName" TEXT NOT NULL,
                "Email" TEXT NOT NULL,
                "PhoneNumber" TEXT NOT NULL,
                "Address" TEXT NOT NULL,
                "City" TEXT NOT NULL,
                "State" TEXT NOT NULL,
                "Pincode" TEXT NOT NULL,
                "TotalAmount" TEXT NOT NULL,
                "OrderDate" TEXT NOT NULL,
                "Status" TEXT NOT NULL
            );
            """);

        await db.Database.ExecuteSqlRawAsync("""
            CREATE TABLE IF NOT EXISTS "OrderItems" (
                "Id" INTEGER NOT NULL CONSTRAINT "PK_OrderItems" PRIMARY KEY AUTOINCREMENT,
                "OrderId" INTEGER NOT NULL,
                "ProductId" INTEGER NOT NULL,
                "ProductName" TEXT NOT NULL,
                "Price" TEXT NOT NULL,
                "Quantity" INTEGER NOT NULL,
                "TotalPrice" TEXT NOT NULL,
                CONSTRAINT "FK_OrderItems_Orders_OrderId" FOREIGN KEY ("OrderId") REFERENCES "Orders" ("Id") ON DELETE CASCADE
            );
            """);

        await db.Database.ExecuteSqlRawAsync(
            """CREATE INDEX IF NOT EXISTS "IX_Orders_UserId_OrderDate" ON "Orders" ("UserId", "OrderDate");""");
        await db.Database.ExecuteSqlRawAsync(
            """CREATE INDEX IF NOT EXISTS "IX_OrderItems_OrderId" ON "OrderItems" ("OrderId");""");
    }
}
