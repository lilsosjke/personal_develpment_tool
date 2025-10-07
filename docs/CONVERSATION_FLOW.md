# Chatbot Conversation Flow Documentation

## Overview

The Weekly Assessment Chatbot uses a structured conversation flow to guide users through a comprehensive self-assessment process. This document details the conversation mechanics, question categories, and flow logic.

## Conversation Architecture

### Flow State Machine

```mermaid
stateDiagram-v2
    [*] --> Greeting
    Greeting --> Achievements
    Achievements --> Mood
    Mood --> Challenges
    Challenges --> Future
    Future --> Completion
    Completion --> [*]

    Achievements --> Achievements : More Questions
    Mood --> Mood : More Questions
    Challenges --> Challenges : More Questions
    Future --> Future : More Questions
```

### Message Types

The system supports four types of messages:

1. **BotQuestion**: Questions posed by the chatbot
2. **UserResponse**: User's answers to questions
3. **BotAcknowledgment**: Chatbot's acknowledgment of user responses
4. **BotGreeting**: Initial greeting and completion messages

## Assessment Categories

### 1. Achievements 🏆

**Purpose**: Capture positive experiences, accomplishments, and wins from the week.

**Question Templates**:

- "What was your biggest win this week?"
- "What accomplishment are you most proud of?"
- "Did you reach any important milestones?"
- "What positive changes did you notice in yourself?"

**Acknowledgment Templates**:

- "That's fantastic! It's wonderful to hear about your success."
- "Congratulations on that achievement! You should be proud."
- "That sounds like a significant accomplishment!"
- "Great work! Those kinds of wins really add up over time."

**Example Conversation**:

```
Bot: What was your biggest win this week?

User: I completed my fitness goals by working out 5 times this week, and I also finished a major project at work that I've been working on for months.

Bot: That's fantastic! It's wonderful to hear about your success.
```

### 2. Mood 😊

**Purpose**: Assess emotional state, energy levels, and overall well-being.

**Question Templates**:

- "How did you feel most days this week?"
- "What emotions came up most frequently for you?"
- "Were there any particularly good or challenging days?"
- "How would you describe your overall energy level?"

**Acknowledgment Templates**:

- "Thank you for sharing how you've been feeling."
- "I appreciate you being open about your emotional experience."
- "It's important to acknowledge and understand our feelings."
- "Your emotional awareness is really valuable."

**Example Conversation**:

```
Bot: How did you feel most days this week?

User: I felt energetic and positive most days. There were a couple of stressful moments at work, but overall my energy level was high and I felt motivated to tackle my goals.

Bot: Thank you for sharing how you've been feeling.
```

### 3. Challenges 🎯

**Purpose**: Identify obstacles, difficulties, and areas for improvement.

**Question Templates**:

- "Did you encounter any challenges with your habits?"
- "What obstacles got in your way this week?"
- "Is there anything you wish had gone differently?"
- "What was the most difficult part of your week?"

**Acknowledgment Templates**:

- "I understand that sounds challenging."
- "Thank you for being honest about the difficulties."
- "Challenges are a normal part of growth and change."
- "It takes courage to face and acknowledge obstacles."

**Example Conversation**:

```
Bot: Did you encounter any challenges with your habits?

User: I struggled a bit with time management this week. There were moments when I felt overwhelmed with my workload and had trouble prioritizing tasks.

Bot: I understand that sounds challenging.
```

### 4. Future 🚀

**Purpose**: Explore goals, intentions, and plans for the upcoming week.

**Question Templates**:

- "What's one thing you'd like to improve next week?"
- "What are you looking forward to?"
- "How can you build on this week's successes?"
- "What would make next week even better?"

**Acknowledgment Templates**:

- "That's a thoughtful goal for moving forward."
- "I love your forward-thinking approach!"
- "Having a clear focus for next week is really helpful."
- "That sounds like a positive direction to explore."

**Example Conversation**:

```
Bot: What's one thing you'd like to improve next week?

User: I want to improve my work-life balance by setting better boundaries with work hours. I'm also looking forward to starting a new book and spending more quality time with my family.

Bot: That's a thoughtful goal for moving forward.
```

## Conversation Flow Logic

### Initialization

1. **Greeting Generation**: Random selection from greeting templates
2. **First Question**: Always starts with "achievements" category
3. **Suggested Responses**: Category-specific response suggestions provided

### Message Processing

```csharp
public async Task<ChatbotResponse> ProcessUserMessageAsync(
    WeeklyAssessment assessment,
    string userMessage,
    CancellationToken cancellationToken = default)
{
    // 1. Add user message to conversation
    var currentCategory = GetCurrentQuestionCategory(assessment.Messages);
    assessment.AddMessage(MessageType.UserResponse, userMessage, currentCategory);

    // 2. Generate acknowledgment
    var acknowledgment = await GenerateAcknowledgmentAsync(userMessage, currentCategory);
    assessment.AddMessage(MessageType.BotAcknowledgment, acknowledgment);

    // 3. Check completion status
    var isComplete = await IsAssessmentCompleteAsync(assessment.Messages);

    if (isComplete)
    {
        return CreateCompletionResponse(acknowledgment);
    }

    // 4. Generate next question
    var nextCategory = GetNextQuestionCategory(assessment.Messages);
    var nextQuestion = await GetNextQuestionAsync(nextCategory, assessment.Messages);
    assessment.AddMessage(MessageType.BotQuestion, nextQuestion, nextCategory);

    // 5. Calculate progress and return response
    return CreateContinuationResponse(acknowledgment, nextQuestion, nextCategory, assessment.Messages);
}
```

### Category Progression

The conversation follows a fixed sequence through categories:

1. **Achievements** → 2. **Mood** → 3. **Challenges** → 4. **Future** → **Complete**

### Completion Detection

An assessment is considered complete when:

- User has provided responses in all four categories
- Each category has at least one user response
- No additional questions are needed

```csharp
public async Task<bool> IsAssessmentCompleteAsync(List<ConversationMessage> messages)
{
    var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
    var categoriesWithResponses = userResponses
        .Select(m => m.QuestionCategory)
        .Where(c => !string.IsNullOrEmpty(c))
        .Distinct()
        .ToList();

    return AssessmentCategories.All(category => categoriesWithResponses.Contains(category));
}
```

## Question Selection Algorithm

### Template-Based Selection

Each category has multiple question templates to provide variety:

```csharp
private static readonly Dictionary<string, List<string>> QuestionTemplates = new()
{
    ["achievements"] = new()
    {
        "What was your biggest win this week?",
        "What accomplishment are you most proud of?",
        "Did you reach any important milestones?",
        "What positive changes did you notice in yourself?"
    },
    // ... other categories
};
```

### Avoiding Repetition

The system tracks previously asked questions to avoid repetition:

```csharp
public async Task<string> GetNextQuestionAsync(string category, List<ConversationMessage> previousMessages)
{
    var askedQuestions = previousMessages
        .Where(m => m.Type == MessageType.BotQuestion && m.QuestionCategory == category)
        .Select(m => m.Content)
        .ToHashSet();

    var availableQuestions = QuestionTemplates[category]
        .Where(q => !askedQuestions.Contains(q))
        .ToList();

    if (!availableQuestions.Any())
    {
        return GetGenericFollowUpQuestion(category);
    }

    return availableQuestions[Random.Next(availableQuestions.Count)];
}
```

### Follow-up Questions

When all template questions are exhausted, generic follow-ups are used:

```csharp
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
```

## Suggested Responses

### Category-Specific Suggestions

Each category provides contextual response suggestions to help users:

```csharp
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
```

## Progress Tracking

### Conversation Progress Calculation

Progress is calculated based on categories completed:

```csharp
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
```

### Progress Milestones

- **0%**: Assessment started, no responses yet
- **25%**: Achievements category completed
- **50%**: Mood category completed
- **75%**: Challenges category completed
- **100%**: All categories completed, assessment ready for analysis

## Error Handling

### Conversation Errors

The system handles various conversation-related errors:

```csharp
public static class ChatbotErrors
{
    public static readonly Error MessageContentEmpty = Error.Problem(
        "Chatbot.MessageContentEmpty",
        "Message content cannot be empty");

    public static readonly Error MessageTooLong = Error.Problem(
        "Chatbot.MessageTooLong",
        "Message content exceeds maximum length of 2000 characters");

    public static readonly Error ConversationTimeout = Error.Problem(
        "Chatbot.ConversationTimeout",
        "Conversation has timed out due to inactivity");

    public static readonly Error MaxMessagesExceeded = Error.Problem(
        "Chatbot.MaxMessagesExceeded",
        "Maximum number of messages per assessment exceeded");
}
```

### Timeout Handling

Conversations automatically timeout after a period of inactivity:

- **Timeout Period**: 24 hours of inactivity
- **Warning**: Sent after 20 hours of inactivity
- **Cleanup**: Expired conversations are cleaned up by background service

### Message Limits

To prevent abuse and ensure reasonable conversation length:

- **Maximum Messages**: 50 messages per assessment
- **Message Length**: 2000 characters maximum
- **Rate Limiting**: 30 messages per minute per user

## Conversation Examples

### Complete Conversation Flow

```
=== GREETING ===
Bot: Hi! Welcome to your weekly check-in. I'm here to help you reflect on your week and plan for success ahead. Ready to get started?

Bot: What was your biggest win this week?

=== ACHIEVEMENTS CATEGORY ===
User: I completed my fitness goals by working out 5 times this week, and I also finished a major project at work that I've been working on for months. I'm really proud of learning a new programming language and successfully implementing it in a real project.

Bot: That's fantastic! It's wonderful to hear about your success.

Bot: What accomplishment are you most proud of?

User: I think I'm most proud of the consistency with my workouts. It's something I've struggled with before, but this week I really stuck to my plan.

Bot: Congratulations on that achievement! You should be proud.

=== MOOD CATEGORY ===
Bot: How did you feel most days this week?

User: I felt energetic and positive most days. There were a couple of stressful moments at work, but overall my energy level was high and I felt motivated to tackle my goals. I had great sleep quality which really helped my mood.

Bot: Thank you for sharing how you've been feeling.

Bot: What emotions came up most frequently for you?

User: Mostly excitement and satisfaction. I felt really good about making progress on my goals. There was some anxiety around the work project deadline, but it was manageable.

Bot: I appreciate you being open about your emotional experience.

=== CHALLENGES CATEGORY ===
Bot: Did you encounter any challenges with your habits?

User: I struggled a bit with time management this week. There were moments when I felt overwhelmed with my workload and had trouble prioritizing tasks. I also found it difficult to maintain my evening routine when work ran late.

Bot: I understand that sounds challenging.

Bot: What obstacles got in your way this week?

User: The main obstacle was unexpected urgent tasks at work that disrupted my planned schedule. Also, I had some social commitments that made it harder to stick to my usual routine.

Bot: Thank you for being honest about the difficulties.

=== FUTURE CATEGORY ===
Bot: What's one thing you'd like to improve next week?

User: I want to improve my work-life balance by setting better boundaries with work hours. I'm looking forward to starting a new book and spending more quality time with my family. I'd like to be more consistent with my morning meditation practice.

Bot: That's a thoughtful goal for moving forward.

Bot: How can you build on this week's successes?

User: I can use the momentum from my workout consistency to establish better routines in other areas. I want to apply the same planning approach that worked for my fitness goals to my work tasks.

Bot: Having a clear focus for next week is really helpful.

=== COMPLETION ===
Bot: Thank you for completing your weekly assessment! I'm now analyzing your responses to create personalized advice for you.

[Assessment marked as complete, AI analysis begins]
```

### Short Conversation Example

```
Bot: Hi! Welcome to your weekly check-in. Ready to get started?

Bot: What was your biggest win this week?

User: I finished reading a book I've been working on for months and started a new exercise routine.

Bot: That's fantastic! It's wonderful to hear about your success.

Bot: How did you feel most days this week?

User: Pretty good overall, energetic and motivated.

Bot: Thank you for sharing how you've been feeling.

Bot: Did you encounter any challenges with your habits?

User: Time management was tough, but I managed to work around it.

Bot: I understand that sounds challenging.

Bot: What's one thing you'd like to improve next week?

User: I want to be more consistent with my new exercise routine and maybe add some meditation.

Bot: That's a thoughtful goal for moving forward. Thank you for completing your weekly assessment! I'm now analyzing your responses to create personalized advice for you.
```

## Customization Options

### Adding New Categories

To add a new assessment category:

1. **Update Category List**:

```csharp
private static readonly List<string> AssessmentCategories = new()
{
    "achievements",
    "mood",
    "challenges",
    "future",
    "new_category" // Add here
};
```

2. **Add Question Templates**:

```csharp
["new_category"] = new()
{
    "Your new question here?",
    "Another question for this category?"
}
```

3. **Add Acknowledgments**:

```csharp
["new_category"] = new()
{
    "Thank you for sharing that information.",
    "I appreciate your response."
}
```

4. **Add Suggested Responses**:

```csharp
"new_category" => new()
{
    "Suggested response 1",
    "Suggested response 2"
}
```

### Modifying Question Flow

The conversation flow can be customized by modifying the category progression logic:

```csharp
private static string GetNextQuestionCategory(List<ConversationMessage> messages)
{
    var userResponses = messages.Where(m => m.Type == MessageType.UserResponse).ToList();
    var categoriesWithResponses = userResponses
        .Select(m => m.QuestionCategory)
        .Where(c => !string.IsNullOrEmpty(c))
        .Distinct()
        .ToList();

    // Custom logic for category progression
    foreach (var category in AssessmentCategories)
    {
        if (!categoriesWithResponses.Contains(category))
        {
            return category;
        }
    }

    return AssessmentCategories.Last();
}
```

### Personalizing Responses

Responses can be personalized based on user data:

```csharp
public async Task<string> GeneratePersonalizedAcknowledgmentAsync(
    string userMessage,
    string questionCategory,
    User user)
{
    var baseAcknowledgment = await GenerateAcknowledgmentAsync(userMessage, questionCategory);

    // Add personalization based on user preferences, history, etc.
    if (user.PreferredName != null)
    {
        return $"{baseAcknowledgment} {user.PreferredName}!";
    }

    return baseAcknowledgment;
}
```

## Analytics and Insights

### Conversation Metrics

The system tracks various conversation metrics:

- **Average Conversation Length**: Number of messages per assessment
- **Category Completion Rates**: Which categories users complete most often
- **Response Quality**: Length and detail of user responses
- **Engagement Patterns**: Time spent in conversation, response frequency

### Response Analysis

User responses are analyzed for:

- **Sentiment Patterns**: Emotional tone across categories
- **Theme Consistency**: Recurring topics and interests
- **Challenge Patterns**: Common obstacles and difficulties
- **Goal Alignment**: Consistency between achievements and future plans

### Conversation Quality Indicators

- **Completion Rate**: Percentage of started conversations that are completed
- **Response Depth**: Average length and detail of user responses
- **Engagement Time**: Time spent in active conversation
- **Follow-up Questions**: Number of additional questions asked per category

This comprehensive conversation flow ensures users have a natural, engaging experience while providing the system with rich data for AI analysis and personalized advice generation.
