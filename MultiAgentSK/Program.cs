using Microsoft.Extensions.Configuration;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.Agents;
using Microsoft.SemanticKernel.Agents.Chat;
using Microsoft.SemanticKernel.ChatCompletion;

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .Build();


string modelId = configuration["OpenRouter:Model"] ?? throw new ArgumentNullException();
string apiKey = configuration["OpenRouter:Apikey"] ?? throw new ArgumentNullException();
string endpoint = configuration["OpenRouter:Endpoint"] ?? throw new ArgumentNullException();

Console.WriteLine($"ModelId: {modelId}\nApiKey: {apiKey}\nEndpoint: {endpoint}\n");
Console.ReadKey();

var kernel = Kernel.CreateBuilder()
.AddOpenAIChatCompletion(modelId, new Uri(endpoint), apiKey)
.Build();

ChatCompletionAgent travelAgent = new()
{
    Name = Params.travelAgentName,
    Instructions = Params.travelAgentInstructions,
    Kernel = kernel
};

ChatCompletionAgent flightAgent = new()
{
    Name = Params.flightAgentName,
    Instructions = Params.flightAgentInstructions,
    Kernel = kernel
};

ChatCompletionAgent travelManager = new()
{
    Name = Params.managerAgentName,
    Instructions = Params.managerAgentInstructions,
    Kernel = kernel
};

KernelFunction terminateFunction = KernelFunctionFactory.CreateFromPrompt(
    $$$"""
    Determine if the travel plan has been approved. If so, respond with a single word: yes.

    History:

    {{$history}}
    """
    );

  KernelFunction selectionFunction = KernelFunctionFactory.CreateFromPrompt(
      $$$"""
      Your job is to determine which participant takes the next turn in a conversation according to the action of the most recent participant.
      State only the name of the participant to take the next turn.

      Choose only from these participants:
      - {{{Params.managerAgentName}}}
      - {{{Params.travelAgentName}}}
      - {{{Params.flightAgentName}}}

      Always follow these steps when selecting the next participant:
      1) After user input, it is {{{Params.travelAgentName}}}'s turn.
      2) After {{{Params.travelAgentName}}} replies, it's {{{Params.flightAgentName}}}'s turn.
      3) After {{{Params.flightAgentName}}} replies, it's {{{Params.managerAgentName}}}'s turn to review and approve the plan.
      4) If the plan is approved, the conversation ends.
      5) If the plan isn't approved, it's {{{Params.travelAgentName}}}'s turn again.

      History:
      {{$history}}
      """
      );

#pragma warning disable SKEXP0110

AgentGroupChat chat = new(travelManager, travelAgent, flightAgent)
{
    ExecutionSettings = new()
    {
        TerminationStrategy = new KernelFunctionTerminationStrategy(terminateFunction, kernel)
        {
            Agents = [travelManager],
            ResultParser = (result) => result.GetValue<string>()?.Contains("yes", StringComparison.OrdinalIgnoreCase) ?? false,
            HistoryVariableName = "history",
            MaximumIterations = 3
        },
        SelectionStrategy = new KernelFunctionSelectionStrategy(selectionFunction, kernel)
        {
            AgentsVariableName = "agents",
            HistoryVariableName = "history"
        }
    }
};
#pragma warning restore SKEXP0110

string prompt = "I live in Sao Paulo, Brazil and I would like to visit Cusco, Peru. I'm on a budget, I want to travel by plane and I would like to stay for maximum 3 days. Please craft a trip plan for me";

chat.AddChatMessage(new ChatMessageContent(AuthorRole.User, prompt));
await foreach (var content in chat.InvokeAsync())
{
    Console.WriteLine();
    Console.WriteLine($"# {content.Role} - {content.AuthorName ?? "*"}: '{content.Content}'");
    Console.WriteLine();
}

Console.WriteLine($"# IS COMPLETE: {chat.IsComplete}");
