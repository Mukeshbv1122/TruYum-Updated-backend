using Microsoft.AspNetCore.Mvc;
using TruYum.Models;
using TruYum.Services;

namespace TruYum.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ChatController : ControllerBase
    {
        private readonly ChatService _chatService;

        public ChatController(ChatService chatService)
        {
            _chatService = chatService;
        }

        [HttpPost("message")]
        public async Task<IActionResult> SendMessage([FromBody] ChatRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Message))
            {
                return BadRequest(new { error = "Message is required" });
            }

            var res = await _chatService.GetResponseAsync(req);
            return Ok(res);
        }
    }
}


