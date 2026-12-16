using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using prjBackend.Rag;
using System.ComponentModel.DataAnnotations;

namespace prjBackend.Controllers
{
    public record AskRequest(
        [Required(ErrorMessage = "請輸入問題")]
        [StringLength(200, ErrorMessage = "問題請在 200 字以內")]
        string Question);

    [Route("api/[controller]")]
    [ApiController]
    public class AssistantController : ControllerBase
    {
        private readonly RagAnswerer _ragAnswer;

        public AssistantController(RagAnswerer ragAnswer)
        {
            _ragAnswer = ragAnswer;
        }

        // POST api/assistant/ask
        [HttpPost("ask")]
        [EnableRateLimiting("assistant")]
        public async Task<ActionResult<RagAnswer>> Ask(AskRequest request)
        {
            var result = await _ragAnswer.AskAsync(request.Question.Trim());
            return Ok(result);
        }
    }
}
