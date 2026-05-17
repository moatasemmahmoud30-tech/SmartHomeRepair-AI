using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Text;

namespace MultiAgent.Plugins
{
    public class RepairSystemPlugin
    {
        private readonly Kernel _kernel;
        private readonly PromptExecutionSettings _executionSettings;

        public RepairSystemPlugin(Kernel kernel)
        {
            _kernel = kernel;
            _executionSettings = new OpenAIPromptExecutionSettings
            {
                Temperature = 0.2f
            };
        }

        [KernelFunction("get_suitable_tool")]
        [Description("Receive an issue type and return required tools.")]
        public async Task<string> GetSuitableToolAsync([Description("The type of home repair issue")] string issueType)
        {
            Console.WriteLine($"\n  ---> [Tool Triggered] Orchestrator is calling ToolRecommendationAgent for: {issueType}");

            ChatCompletionAgent toolAgent = new ChatCompletionAgent()
            {
                Name = "ToolRecommendationAgent",
                Instructions = @"You are a tool recommendation expert. 
                                 Receive an issue type and return the required tools.
                                 Examples: Pipe leak -> wrench, pipe sealant. Electrical issue -> insulated gloves, screwdriver.
                                 Return array of strings representing the tools.",
                Kernel = _kernel,
                Arguments = new KernelArguments(_executionSettings)
            };

            return await InvokeAgentSafelyAsync(toolAgent, $"Issue Type: {issueType}");
        }

        [KernelFunction("get_steps")]
        [Description("Provide step-by-step repair instructions based on issue type.")]
        public async Task<string> GetStepsAsync([Description("The type of home repair issue")] string issueType)
        {
            Console.WriteLine($"\n  ---> [Tool Triggered] Orchestrator is calling RepairStepsAgent for: {issueType}");

            ChatCompletionAgent stepsAgent = new ChatCompletionAgent()
            {
                Name = "RepairStepsAgent",
                Instructions = @"You are a repair instructor. 
                                 Provide step-by-step repair instructions based on the issue type.
                                 Return the steps List.",
                Kernel = _kernel,
                Arguments = new KernelArguments(_executionSettings)
            };

            return await InvokeAgentSafelyAsync(stepsAgent, $"Issue Type: {issueType}");
        }

        [KernelFunction("schedule_repair")]
        [Description("Schedule a professional repair and return the date and time.")]
        public async Task<string> ScheduleRepairAsync([Description("The type of home repair issue")] string issueType)
        {
            Console.WriteLine($"\n  ---> [Tool Triggered] Orchestrator is calling SchedulingAgent for: {issueType}");

            ChatCompletionAgent schedulingAgent = new ChatCompletionAgent()
            {
                Name = "SchedulingAgent",
                Instructions = @"You are a scheduling assistant. 
                                 Schedule a professional repair appointment for the issue.
                                 Return The fields: date (must be after 3 days from 17/5/2026) and time.",
                Kernel = _kernel,
                Arguments = new KernelArguments(_executionSettings)
            };

            return await InvokeAgentSafelyAsync(schedulingAgent, $"Issue Type: {issueType}");
        }

        [KernelFunction("estimate_cost")]
        [Description("Estimate the repair cost based on the issue type.")]
        public async Task<string> EstimateCostAsync([Description("The type of home repair issue")] string issueType)
        {
            Console.WriteLine($"\n  ---> [Tool Triggered] Orchestrator is calling CostEstimationAgent for: {issueType}");

            ChatCompletionAgent costAgent = new ChatCompletionAgent()
            {
                Name = "CostEstimationAgent",
                Instructions = @"You are a cost estimation expert. 
                                 Estimate the repair cost based on the issue type.
                                 Return ONLY Single Field: estimated_cost.",
                Kernel = _kernel,
                Arguments = new KernelArguments(_executionSettings)
            };

            return await InvokeAgentSafelyAsync(costAgent, $"Issue Type: {issueType}");
        }

        private async Task<string> InvokeAgentSafelyAsync(ChatCompletionAgent agent, string input)
        {
            ChatHistory localHistory = new ChatHistory();
            localHistory.AddUserMessage(input);

            StringBuilder responseBuilder = new StringBuilder();
            await foreach (ChatMessageContent message in agent.InvokeAsync(localHistory))
            {
                responseBuilder.Append(message.Content);
            }

            return responseBuilder.ToString();
        }
    }
}