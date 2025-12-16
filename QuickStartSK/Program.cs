using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.OpenAI;

var configuration = new ConfigurationBuilder()
    .AddUserSecrets<Program>()
    .Build();


string modelId = configuration["OpenRouter:Model"] ?? throw new ArgumentNullException();
string apiKey = configuration["OpenRouter:Apikey"] ?? throw new ArgumentNullException();
string endpoint = configuration["OpenRouter:Endpoint"] ?? throw new ArgumentNullException();

Console.WriteLine($"ModelId: {modelId}\nApiKey: {apiKey}\nEndpoint: {endpoint}\n");
Console.ReadKey();

var builder = Kernel.CreateBuilder()
.AddOpenAIChatCompletion(modelId, new Uri(endpoint), apiKey);

builder.Services.AddLogging(services => services.AddConsole().SetMinimumLevel(LogLevel.Trace));

var kernel = builder.Build();

var chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();

kernel.Plugins.AddFromType<LightsPlugin>("Lights");

OpenAIPromptExecutionSettings openAIPromptExecutionSettings = new()
{
    FunctionChoiceBehavior = FunctionChoiceBehavior.Auto()
};

var history = new ChatHistory();

// Initiate a chat
string? userInput;
do {
    // Collect user input
    Console.Write("User > ");
    userInput = Console.ReadLine();

    if (userInput is null || userInput.Equals("exit", StringComparison.CurrentCultureIgnoreCase)) 
        break;
    
    // Add user input
    history.AddUserMessage(userInput);

    // Get the response from the AI
    var result = await chatCompletionService.GetChatMessageContentAsync(
        history,
        executionSettings: openAIPromptExecutionSettings,
        kernel: kernel);

    // Print the results
    Console.WriteLine($"Assistant > {result}");

    // Add the message from the agent to the chat history
    history.AddMessage(result.Role, result.Content ?? string.Empty);
} while (userInput is not null);