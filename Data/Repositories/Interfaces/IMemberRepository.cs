using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IMemberRepository
{
    Task<IReadOnlyList<Member>> GetMembersAsync(string displayName, string currentMemberId);
    Task<Member?> GetMemberByIdAsync(string id);
    Task<bool> DisplayNameExistsAsync(string displayName);
    Task<Member?> GetMemberForPhotoUpdate(string id);
    void Update(Member member);
    void AddPhoto(Photo photo);
    void RemovePhoto(Photo photo);
}