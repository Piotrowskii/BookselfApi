using Bookself.Entities;
using Microsoft.AspNetCore.Identity;

namespace Bookself.Data;

public static class Seed
{
    public static async Task SeedDatabaseAsync(AppDbContext context, UserManager<AppUser> userManager)
    {
        // Prevent re-seeding if data already exists
        if (context.Users.Any()) return; 

        var now = DateTime.UtcNow;
        var random = new Random();

        // 1. Create the ISBN Book
        var isbnBook = new IsbnBook { Isbn = "978-3-16-148410-0", Title = "Mastering Entity Framework", Authors = ["Jane Doe"] };
        context.Add(isbnBook);

        // 2. Create Users, Members, and their SyncInfo via UserManager
        var u1Id = Guid.CreateVersion7().ToString();
        var u2Id = Guid.CreateVersion7().ToString();

        var u1 = new AppUser { Id = u1Id, UserName = "alice@test.com", Email = "alice@test.com", Member = new Member { Id = u1Id, DisplayName = "Alice", Country = "Poland", Created = now, SyncInfo = new SyncInfo { MemberId = u1Id, LastSyncDate = now, Member = null! } } };
        var u2 = new AppUser { Id = u2Id, UserName = "bob@test.com", Email = "bob@test.com", Member = new Member { Id = u2Id, DisplayName = "Bob", Country = "Poland", Created = now, SyncInfo = new SyncInfo { MemberId = u2Id, LastSyncDate = now, Member = null! } } };
        
        // Create users and assign the Member role
        await userManager.CreateAsync(u1, "zaq1@WSX");
        await userManager.AddToRoleAsync(u1, "Member");

        await userManager.CreateAsync(u2, "zaq1@WSX");
        await userManager.AddToRoleAsync(u2, "Member");

        // 3. Make them friends
        context.Add(new MemberFriend { MemberId = u1Id, FriendId = u2Id, FriendshipStatus = FriendshipStatus.accepted });
        context.Add(new MemberFriend { MemberId = u2Id, FriendId = u1Id, FriendshipStatus = FriendshipStatus.accepted });

        // 4. Generate Bookshelves, Shelves, and Books for both users
        foreach (var userId in new[] { u1Id, u2Id })
        {
            var bookshelfId = Guid.CreateVersion7();
            context.Add(new Bookshelf { Id = bookshelfId, Name = "My Main Bookshelf", MemberId = userId, UpdatedAt = now });

            // Create 6 shelves
            var shelves = Enumerable.Range(1, 6).Select(i => new Shelf { Id = Guid.CreateVersion7(), Order = i, BookshelfId = bookshelfId, UpdatedAt = now }).ToList();
            context.AddRange(shelves);

            // Create 20 member books
            for (int i = 1; i <= 20; i++)
            {
                var bookId = Guid.CreateVersion7();
                var shelfBookId = Guid.CreateVersion7();
                
                // Put first 15 books in Shelf 1, and 1 book in each of the remaining 5 shelves
                var targetShelfId = i <= 15 ? shelves[0].Id : shelves[i - 15].Id; 
                var isSpecialIsbnBook = i == 1; // First book gets the ISBN reference
                
                var randomStatus = (MemberBookStatus)random.Next(0, 5);
                var randomAuthor = random.Next(0, 2) == 0 ? "Author 1" : "Author 2";

                context.Add(new MemberBook { Id = bookId, MemberId = userId, Title = $"Seeded Book {i}", Authors = [randomAuthor], BookStatus = randomStatus, AddedAt = now, UpdatedAt = now, IsFavourite = false, ShelfBookId = shelfBookId, Isbn = isSpecialIsbnBook ? isbnBook.Isbn : null });
                context.Add(new ShelfBook { Id = shelfBookId, Order = i, MemberBookId = bookId, ShelfId = targetShelfId, UpdatedAt = now }); 
            }
        }

        await context.SaveChangesAsync();
    }
}