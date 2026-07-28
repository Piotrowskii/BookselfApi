using Bookself.Entities;

public interface IMemberRepository
{
    Task<IReadOnlyList<Member>> GetMembersAsync(string displayName, string currentMemberId);
    Task<Member?> GetMemberByIdAsync(string id);
    void Update(Member member);
}