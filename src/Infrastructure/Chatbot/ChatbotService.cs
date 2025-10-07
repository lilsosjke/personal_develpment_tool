using Application.Abstractions.Chatbot;
using Domain.Assessments;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Chatbot;

/// <summary>
/// Chatbot service that manages conversation flow and generates contextual responses
/// </summary>
public class ChatbotService : IChatbotService
{
    private readonly ILogger<ChatbotService> _logger;

    // Assessment categories in order
    private static readonly List<string> AssessmentCategories = new()
    {
        "achievements",
        "mood",
        "challenges",
        "future"
    };

    // Question templates for each category
    private static readonly Dictionary<string, List<string>> QuestionTemplates = new()
    {
        ["achievements"] = new()
        {
            "What was your biggest win this week?",
            "What accomplishment are you most proud of?",
            "Did you reach any important milestones?",
            "What positive changes did you notice in yourself?"
        },
        ["mood"] = new()
        {
            "How did you feel most days this week?",
            "What emotions came up most frequently for you?",
            "Were there any particularly good or challenging days?",
            "How would you describe your overall energy level?"
        },
        ["challenges"] = new()
        {
            "Did you encounter any challenges with your habits?",
            "What obstacles got in your way this week?",
            "Is there anything you wish had gone differently?",
            "What was the most difficult part of your week?"
        },
        ["future"] = new()
        {
            "What's one thing you'd like to improve next week?",
            "What are you looking forward to?",
            "How can you build on this week's successes?",
            "What would make next week even better?"
        }
    };

    // Acknowledgment templates
    private static readonly Dictionary<string, List<string>> AcknowledgmentTemplates = new()
    {
        ["achievements"] = new()
        {
            "That's fantastic! It's wonderful to hear about your success.",
            "Congratulations on that achievement! You should be proud.",
            "That sounds like a significant accomplishment!",
            "Great work! Those kinds of wins really add up over time."
        },
        ["mood"] = new()
        {
            "Thank you for sharing how you've been feeling.",
            "I appreciate you being open about your emotional experience.",
            "It's important to acknowledge and understand our feelings.",
            "Your emotional awareness is really valuable."
        },
        ["challenges"] = new()
        {
            "I understand that sounds challenging.",
            "Thank you for being honest about the difficulties.",
            "Challenges are a normal part of growth and change.",
            "It takes courage to face and acknowledge obstacles."
        },
        ["future"] = new()
        {
            "That's a thoughtful goal for moving forward.",
            "I love your forward-thinking approach!",
            "Having a clear focus for next week is really helpful.",
            "That sounds like a positive direction to explore."
        }
    };

    public ChatbotService(ILogger<ChatbotService> logger)
    {
        _logger = logger;
    }

    public async Task<ChatbotResponse> ProcessUserMessageAsync(
        WeeklyAssessment assessment,
        string userMessage,
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Processing user message for assessment {AssessmentId}", assessment.Id);

            // Add user message to conversation
            var currentCategory = GetCurrentQuestionCategory(assessment.Messages);
            assessment.AddMessage(MessageType.UserResponse, userMessage, currentCategory);

            // Generate acknowledgment
            var acknowledgment = await GenerateAcknowledgmentAsync(userMessage, currentCategory, cancellationToken);
            assessment.AddMessage(MessageType.BotAcknowledgment, acknowledgment);

            // Check if assessment is complete
            var isComplete = await IsAssessmentCompleteAsync(assessment.Messages, cancellationToken);

            if (isComplete)
            {
                return new ChatbotResponse
                {
                    BotMessage = acknowledgment + " Thank you for completing your weekly assessment! I'm now analyzing your responses to create personalized advice for you.",
                    IsQuestionComplete = true,
                    IsAssessmentComplete = true,
                    ConversationProgress = 100
                };
            }

            // Get next question
            var nextCategory = GetNextQuestionCategory(assessment.Messages);
            var nextQuestion = await GetNextQuestionAsync(nextCategory, assessment.Messages, cancellationToken);
            assessment.AddMessage(MessageType.BotQuestion, nextQuestion, nextCategory);

            var progress = CalculateConversationProgress(assessment.Messages);

            return new ChatbotResponse
            {
                BotMessage = $"{acknowledgment}\n\n{nextQuestion}",
                IsQuestionComplete = false,
                IsAssessmentComplete = false,
                NextQuestionCategory = nextCategory,
                SuggestedResponses = GetSuggestedResponses(nextCategory),
                ConversationProgress = progress
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing user message for assessment {AssessmentId}", assessment.Id);
            throw;
        }
    }

    public async Task<string> GetGreetingMessageAsync(CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        var greetings = new[]
        {
            "Hi! Welcome to your weekly check-in. I'm here to help you reflect on your week and plan for success ahead. Ready to get started?",
            "Hello! Time for your weekly reflection session. I'll ask you a few questions about your week to help you gain insights and create a plan for moving forward. Shall we begin?",
            "Welcome back! I'm excited to hear about your week and help you discover patterns and opportunities for growth. Are you ready to dive in?"
        };

        var random = new Random();
        return greetings[random.Next(greetings.Length)];
    }

    public async Task<string> GetNextQuestionAsync(
        string category,
        List<ConversationMessage> previousMessages,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        if (!QuestionTemplates.TryGetValue(category, out var questions))
        {
            throw new ArgumentException($"Unknown question category: {category}");
        }

        // Get questions already asked in this category
        var askedQuestions = previousMessages
            .Where(m => m.Type == MessageType.BotQuestion && m.QuestionCategory == category)
            .Select(m => m.Content)
            .ToHashSet();

        // Find first unasked question
        var availableQuestions = questions.Where(q => !askedQuestions.Contains(q)).ToList();

        if (!availableQuestions.Any())
        {
            // All questions asked, use a generic follow-up
            return GetGenericFollowUpQuestion(category);
        }

        var random = new Random();
        return availableQuestions[random.Next(availableQuestions.Count)];
    }

    public async Task<bool> IsAssessmentCompleteAsync(
        List<ConversationMessage> messages,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        // Check if we have user responses for all categories
        var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
        var categoriesWithResponses = userResponses
            .Select(m => m.QuestionCategory)
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct()
            .ToList();

        return AssessmentCategories.All(category => categoriesWithResponses.Contains(category));
    }

    public async Task<string> GenerateAcknowledgmentAsync(
        string userMessage,
        string questionCategory,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        if (!AcknowledgmentTemplates.TryGetValue(questionCategory, out var acknowledgments))
        {
            return "Thank you for sharing that with me.";
        }

        var random = new Random();
        return acknowledgments[random.Next(acknowledgments.Count)];
    }

    public async Task<string> GetCompletionMessageAsync(
        AssessmentAnalysis analysis,
        CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;

        var moodMessage = analysis.MoodScore switch
        {
            >= 8 => "You're radiating positive energy! Your mood score of {0:F1}/10 shows you're in a great place.",
            >= 6 => "You're maintaining a good balance with a mood score of {0:F1}/10. Keep nurturing what's working!",
            >= 4 => "Your mood score of {0:F1}/10 suggests some ups and downs this week, which is completely normal.",
            _ => "Your mood score of {0:F1}/10 indicates this week has been challenging. Remember, tough times don't last, but resilient people do."
        };

        var completionMessage = string.Format(moodMessage, analysis.MoodScore);

        if (analysis.Achievements.Any())
        {
            completionMessage += $" I'm particularly impressed by your achievement: '{analysis.Achievements.First()}'.";
        }

        completionMessage += " I've created some personalized advice and tasks to help you continue growing. Check your dashboard to see your recommendations!";

        return completionMessage;
    }

    private static string GetCurrentQuestionCategory(List<ConversationMessage> messages)
    {
        var lastBotQuestion = messages
            .Where(m => m.Type == MessageType.BotQuestion)
            .OrderByDescending(m => m.SequenceNumber)
            .FirstOrDefault();

        return lastBotQuestion?.QuestionCategory ?? "achievements"; // Default to first category
    }

    private static string GetNextQuestionCategory(List<ConversationMessage> messages)
    {
        var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
        var categoriesWithResponses = userResponses
            .Select(m => m.QuestionCategory)
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct()
            .ToList();

        // Find first category without a response
        foreach (var category in AssessmentCategories)
        {
            if (!categoriesWithResponses.Contains(category))
            {
                return category;
            }
        }

        return AssessmentCategories.Last(); // Default to last category if all have responses
    }

    private static int CalculateConversationProgress(List<ConversationMessage> messages)
    {
        var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
        var categoriesWithResponses = userResponses
            .Select(m => m.QuestionCategory)
            .Where(c => !string.IsNullOrEmpty(c))
            .Distinct()
            .Count();

        return (int)((double)categoriesWithResponses / AssessmentCategories.Count * 100);
    }

    private static List<string> GetSuggestedResponses(string category)
    {
        return category switch
        {
            "achievements" => new()
            {
                "I completed my daily exercise routine",
                "I finished an important project at work",
                "I learned something new",
                "I spent quality time with family"
            },
            "mood" => new()
            {
                "I felt energetic and positive most days",
                "I had some ups and downs but overall okay",
                "I felt stressed but managed to cope",
                "I felt calm and balanced"
            },
            "challenges" => new()
            {
                "I struggled with time management",
                "I had trouble staying motivated",
                "I faced some health issues",
                "I had difficulty with my routine"
            },
            "future" => new()
            {
                "I want to be more consistent with my habits",
                "I'd like to improve my work-life balance",
                "I want to focus on my health and wellness",
                "I'd like to learn something new"
            },
            _ => new List<string>()
        };
    }

    private static string GetGenericFollowUpQuestion(string category)
    {
        return category switch
        {
            "achievements" => "Is there anything else you're proud of from this week?",
            "mood" => "How do you think your mood affected your daily activities?",
            "challenges" => "Are there any other obstacles you'd like to mention?",
            "future" => "What other goals are you considering for next week?",
            _ => "Is there anything else you'd like to share about this topic?"
        };
    }
}