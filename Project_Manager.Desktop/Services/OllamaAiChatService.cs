using Microsoft.Extensions.AI;
using OllamaSharp;
using Project_Manager.Desktop.Models;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Project_Manager.Desktop.Services
{
    public sealed class OllamaAiChatService
    {
        private readonly IChatClient _chatClient;

        public string ModelName { get; }

        public OllamaAiChatService(
            string endpoint,
            string modelName)
        {
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                throw new ArgumentException(
                    "The Ollama endpoint is required.",
                    nameof(endpoint));
            }

            if (string.IsNullOrWhiteSpace(modelName))
            {
                throw new ArgumentException(
                    "The model name is required.",
                    nameof(modelName));
            }

            ModelName =
                modelName;

            _chatClient =
                new OllamaApiClient(
                    new Uri(endpoint),
                    modelName);
        }

        public async IAsyncEnumerable<string> StreamAnswerAsync(
            string question,
            ProjectConversationContext conversationContext,
            [EnumeratorCancellation]
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(question))
            {
                throw new ArgumentException(
                    "The question cannot be empty.",
                    nameof(question));
            }

            var messages =
                new List<ChatMessage>
                {
                    new(
                        ChatRole.System,
                        """
                        You are the local AI assistant inside a
                        construction project reporting application.

                        Answer general questions clearly and briefly.

                        A previous conversation turn may be supplied
                        so you can understand follow-up references.

                        Never claim that you directly inspected the
                        database, Excel reports, charts, or project
                        records unless verified project data was
                        explicitly supplied to you.
                        """)
                };

            if (!string.IsNullOrWhiteSpace(
                    conversationContext.LastUserQuestion))
            {
                messages.Add(
                    new ChatMessage(
                        ChatRole.User,
                        conversationContext.LastUserQuestion));
            }

            if (!string.IsNullOrWhiteSpace(
                    conversationContext.LastAssistantAnswer))
            {
                string previousAnswer =
                    conversationContext.LastAssistantAnswer;

                if (previousAnswer.Length > 4000)
                {
                    previousAnswer =
                        previousAnswer[..4000];
                }

                messages.Add(
                    new ChatMessage(
                        ChatRole.Assistant,
                        previousAnswer));
            }

            messages.Add(
                new ChatMessage(
                    ChatRole.User,
                    question.Trim()));

            await foreach (
                ChatResponseUpdate update
                in _chatClient.GetStreamingResponseAsync(
                    messages,
                    cancellationToken:
                        cancellationToken))
            {
                cancellationToken
                    .ThrowIfCancellationRequested();

                if (!string.IsNullOrWhiteSpace(
                        update.Text))
                {
                    yield return update.Text;
                }
            }
        }
    }
}