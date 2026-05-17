using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using MultiAgent.Memory;
using MultiAgent.Plugins;
using System.Text;
using System.Threading.Tasks;

namespace MultiAgent.Agents
{
    public class RepairOrchestratorService
    {
        private readonly Kernel _kernel;
        private readonly SessionStore _sessionStore;

        public RepairOrchestratorService(Kernel kernel, SessionStore sessionStore)
        {
            _kernel = kernel;
            _sessionStore = sessionStore;
        }

        public async Task<string> OrchestrateRepairAsync(string userId, string prompt, byte[]? imageBytes, string? mimeType)
        {
            ChatHistory userSessionHistory = _sessionStore.GetOrCreateThread(userId);

            OpenAIPromptExecutionSettings executionSettings = new OpenAIPromptExecutionSettings
            {
                FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
            };

            ChatCompletionAgent orchestratorAgent = new ChatCompletionAgent
            {
                Name = "RepairOrchestratorAgent",
                Instructions = @"You are the RepairOrchestratorAgent. You control the full workflow for home repairs.
    
    CRITICAL MEMORY MANAGEMENT RULE:
    Always analyze the LATEST user message and any newly attached image as the primary current problem. 
    If the user shifts topics, uploads an image of a completely different issue (e.g., switching from plumbing to a broken door), or asks to fix a new problem, you MUST pivot entirely. 
    Do NOT let the previous chat history blind you to a visible change in the current problem or image. Re-evaluate the issue type from scratch based on the newest input.

    STRICT FLOW:
    1. Analyze the latest user input (and image if provided) to determine the current issue type using your LLM capabilities. Do NOT use a tool for this.
    2. Call get_suitable_tool to determine what equipment is needed for this specific issue.
    3. Determine if the current issue is simple (DIY) or complex (Requires a Professional).
    
    4. IF SIMPLE (DIY):
       - Call get_steps to get guide instructions.
       - Return a well-structured , designed and readable answer only in this format:
        -The Issue:
        -Tools Required:
        -Step-by-Step Instructions:
       
    5. IF COMPLEX (Professional Required):
       - Call get_steps to outline the professional repair procedure.
       - Call schedule_repair to book the contractor dispatch.
       - Call estimate_cost to calculate the industrial rate.
      - Return a well-structured , designed and readable answer only in this format:
        -The Issue:
        -Tools Required:
        -Step-by-Step Instructions:
        -Scheduled Repair Date & Time:
        -Estimated Cost:
    
    RULES:
    - Never generate tools, steps, schedules, or costs manually. Always execute the corresponding tools.",
                Kernel = _kernel,
                Arguments = new KernelArguments(executionSettings)
            };

            ChatMessageContentItemCollection messageItems = new ChatMessageContentItemCollection();

            messageItems.Add(new TextContent(prompt));

            if (imageBytes != null && !string.IsNullOrWhiteSpace(mimeType))
            {
                messageItems.Add(new ImageContent(imageBytes, mimeType));
            }

            userSessionHistory.Add(new ChatMessageContent(AuthorRole.User, messageItems));

            StringBuilder responseBuilder = new StringBuilder();

            try
            {
                Console.WriteLine("\n[System] Connecting to OpenAI...");

                await foreach (ChatMessageContent msg in orchestratorAgent.InvokeAsync(userSessionHistory))
                {
                    responseBuilder.Append(msg.Content);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[CRITICAL ERROR] {ex.Message}");

                if (ex.InnerException != null)
                {
                    Console.WriteLine($"[INNER EXCEPTION] {ex.InnerException.Message}");
                }

                return $"System Error: {ex.Message} | Inner: {ex.InnerException?.Message}";
            }

            return responseBuilder.ToString();
        }
    }
}