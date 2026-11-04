using Bookself.Entities.Enums;

namespace Bookself.DTOs;

public class MemberProfileDto
{
    public required string MemberId { get; set; }
    public FriendConnectionStatus FriendshipStatus { get; set; } = FriendConnectionStatus.None;
    public required int TotalBooksCount { get; set; }
    public required int ReadBooksCount { get; set; }
    
    public required List<string> TopAuthors { get; set; }
    public required List<BookProfileSummaryDto> RecentlyAddedBooks { get; set; }
    public required List<BookProfileSummaryDto> RecentlyRead { get; set; }
    public required List<BookProfileSummaryDto> recentlyFavourited { get; set; }
    public required List<BookProfileSummaryDto> CurrentlyReading { get; set; }
    public required List<BookProfileSummaryDto> SuperFavourites { get; set; }
    public required List<AchievementDto> Achievements { get; set; }
}

public class BookProfileSummaryDto
{
    public required Guid Id { get; set; }
    public string? Isbn { get; set; }
    public required string Title { get; set; }
    public required List<string> Authors { get; set; }
    public string? CoverUrl { get; set; }
    public int NumberOfCopies { get; set; } = 1;
    public required DateTime AddedAt { get; set; }
    public required DateTime UpdatedAt { get; set; }
}