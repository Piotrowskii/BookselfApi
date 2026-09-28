using Bookself.Entities;
using Bookself.Entities.Abstractions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Bookself.Data;

public class AppDbContext(DbContextOptions options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<IsbnBook> IsbnBooks { get; set; }
    public DbSet<Bookshelf> Bookshelves { get; set; }
    public DbSet<Member> Members { get; set; }
    public DbSet<MemberBook> MemberBooks { get; set; }
    public DbSet<MemberFriend> MemberFriends { get; set; }
    public DbSet<Shelf> Shelves { get; set; }
    public DbSet<ShelfBook> ShelfBooks { get; set; }
    public DbSet<MemberPreferences> MemberPreferences { get; set; }
    public DbSet<Photo> Photos { get; set; }
    public DbSet<BookCover> BookCovers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasSequence<long>("GlobalRowVersionSeq");

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(SyncEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .Property("RowVersion")
                    .HasDefaultValueSql("nextval('\"GlobalRowVersionSeq\"')")
                    .ValueGeneratedOnAddOrUpdate()
                    .IsConcurrencyToken();
            }
        }

        // IsbnBook <---> MemberBook
        modelBuilder.Entity<MemberBook>()
            .HasOne(x => x.IsbnBook)
            .WithMany(x => x.MemberBooks)
            .HasForeignKey(x => x.IsbnBookId)
            .OnDelete(DeleteBehavior.SetNull);
        
        modelBuilder.Entity<IsbnBook>()
            .HasIndex(x => x.Isbn);
        
        modelBuilder.Entity<IsbnBook>()
            .PrimitiveCollection(x => x.Sources)
            .ElementType()
            .HasConversion<string>();
        
        // IsbnBook <---> BookCover
        modelBuilder.Entity<BookCover>()
            .HasOne(x => x.IsbnBook)
            .WithMany(x => x.Covers)
            .HasForeignKey(x => x.IsbnBookId)
            .OnDelete(DeleteBehavior.Cascade);
        
        modelBuilder.Entity<BookCover>()
            .Property(x => x.Source)
            .HasConversion<string>();

        // Member <---> AppUser
        modelBuilder.Entity<Member>()
            .HasOne(x => x.AppUser)
            .WithOne(x => x.Member)
            .HasForeignKey<Member>(m => m.Id)
            .OnDelete(DeleteBehavior.Cascade);

        // Member <---> MemberFriends
        modelBuilder.Entity<MemberFriend>()
            .HasKey(x => new { x.MemberId, x.FriendId });

        modelBuilder.Entity<Member>()
            .HasMany(m => m.Friendships)
            .WithOne(f => f.Member)
            .HasForeignKey(f => f.MemberId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<MemberFriend>()
            .HasOne(x => x.Friend)
            .WithMany()
            .HasForeignKey(x => x.FriendId)
            .OnDelete(DeleteBehavior.Restrict);

        // Member <---> Book
        modelBuilder.Entity<MemberBook>()
            .HasOne(x => x.Member)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.MemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Bookshelf <---> Member
        modelBuilder.Entity<Bookshelf>()
            .HasOne(x => x.Member)
            .WithMany(x => x.BookShelves)
            .HasForeignKey(x => x.MemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Shelf <---> Bookshelf
        modelBuilder.Entity<Shelf>()
            .HasOne(x => x.Bookshelf)
            .WithMany(x => x.Shelves)
            .HasForeignKey(x => x.BookshelfId)
            .OnDelete(DeleteBehavior.Cascade);

        // Shelfbook <---> Shelf
        modelBuilder.Entity<ShelfBook>()
            .HasOne(x => x.Shelf)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.ShelfId)
            .OnDelete(DeleteBehavior.Cascade);

        // Shelfbook <---> MemberBook
        modelBuilder.Entity<ShelfBook>()
            .HasOne(x => x.MemberBook)
            .WithMany(x => x.ShelfBooks)
            .HasForeignKey(x => x.MemberBookId)
            .OnDelete(DeleteBehavior.Cascade);

        // Member <---> MemberPreferences
        modelBuilder.Entity<MemberPreferences>()
            .HasOne(x => x.Member)
            .WithOne()
            .HasForeignKey<MemberPreferences>(x => x.MemberId)
            .OnDelete(DeleteBehavior.Cascade);

        // Index for case-insensitive DisplayName lookups
        modelBuilder.Entity<Member>()
            .HasIndex(m => m.DisplayName)
            .HasDatabaseName("IX_Members_DisplayName_Lower");

        modelBuilder.Entity<IsbnBook>()
            .Property(x => x.Source)
            .HasConversion<string>();

        // Member <---> Photo
        modelBuilder.Entity<Member>()
            .HasOne(m => m.Photo)
            .WithOne(p => p.Member)
            .HasForeignKey<Photo>(p => p.MemberId);
    }
}

