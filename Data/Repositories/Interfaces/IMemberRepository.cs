using Bookself.DTOs;
using Bookself.Entities;

namespace Bookself.Data.Repositories.Interfaces;

public interface IMemberRepository
{
    Task<IReadOnlyList<Member>> GetMembersAsync(string displayName, string currentMemberId);
    Task<Member?> GetMemberByIdAsync(string id);
    void Update(Member member);
}