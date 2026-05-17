using Microsoft.AspNetCore.Mvc;
using MultiAgent.Agents;
using MultiAgent.Memory;
using System.Threading.Tasks;

namespace MultiAgent.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RepairController : ControllerBase
    {
        private readonly RepairOrchestratorService _orchestratorService;
        private readonly SessionStore _sessionStore;

        public RepairController(RepairOrchestratorService orchestratorService, SessionStore sessionStore)
        {
            _orchestratorService = orchestratorService;
            _sessionStore = sessionStore;
        }

        [HttpPost("analyze")]
        public async Task<IActionResult> AnalyzeIssue(
            [FromForm] string userId,
            [FromForm] string prompt,
            IFormFile? imageFile = null)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest("User ID is required to maintain session state.");
            }

            byte[]? fileBytes = null;
            string? mimeType = null;

            if (imageFile != null && imageFile.Length > 0)
            {
                using (MemoryStream ms = new MemoryStream())
                {
                    await imageFile.CopyToAsync(ms);
                    fileBytes = ms.ToArray();
                    mimeType = imageFile.ContentType;
                }
            }

            string result = await _orchestratorService.OrchestrateRepairAsync(userId, prompt, fileBytes, mimeType);

            return Ok(result);
        }

        [HttpPost("clear")]
        public IActionResult ClearSession([FromForm] string userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest("User ID is required.");
            }

            _sessionStore.ClearSession(userId);
            return Ok("Session cleared successfully.");
        }
    }
}