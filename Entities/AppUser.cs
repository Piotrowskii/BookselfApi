using Microsoft.AspNetCore.Identity;

/* 
required przy własciwościach nie null (oprócz klucza)
przy polach navigacyjnych jeżeli nie jest to lista to dodać odpowiadające pole id
inicjować wartości nawigacyjne na null! albo []
*/

namespace Bookself.Entities;
public class AppUser: IdentityUser
{
    public string? RefreshToken {get; set;}
    public DateTime? RefreshTokenExpiry {get; set;}

    //nav
    public Member Member {get; set;} = null!;
}

