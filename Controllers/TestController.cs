using Bookself.Extensions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Bookself.Controllers;

public class TestController : BaseApiController
{
    [HttpGet("ping")]

    public IActionResult Ping()
    {
        return Ok(new {message = "pong", status = "success"});
    }

    [Authorize]
    [HttpGet("auth-ping")]
    public IActionResult AuthPing()
    {
        return Ok(new {message = "authorized pong", status = "success", user_ID = User.GetMemberId()});
    }
}