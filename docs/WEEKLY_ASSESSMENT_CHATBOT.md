# Weekly Assessment Chatbot

A comprehensive self-assessment system that uses AI-powered conversation analysis to provide personalized insights and actionable advice for personal development.

## Overview

The Weekly Assessment Chatbot is an intelligent system that guides users through structured weekly self-assessments, analyzes their responses using AI, and generates personalized advice to support their personal development journey.

### Key Features

- 🤖 **Interactive Chatbot**: Conversational interface for natural assessment experience
- 🧠 **AI Analysis**: Sentiment analysis, mood scoring, and theme extraction
- 📊 **Personal Insights**: Comprehensive scoreboard with trends and analytics
- 🎯 **Actionable Advice**: Personalized recommendations based on assessment results
- 📈 **Progress Tracking**: Historical data and trend analysis
- 🔄 **Habit Integration**: Correlation with existing habit tracking data

## Architecture

### System Components

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Web API       │    │  Application    │    │    Domain       │
│                 │    │     Layer       │    │     Layer       │
│ • Endpoints     │───▶│ • Commands      │───▶│ • Entities      │
│ • Middleware    │    │ • Queries       │    │ • Events        │
│ • Validation    │    │ • Handlers      │    │ • Errors        │
└─────────────────┘    └─────────────────┘    └─────────────────┘
         │                       │                       │
         ▼                       ▼                       ▼
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│ Infrastructure  │    │   Background    │    │    Database     │
│                 │    │    Services     │    │                 │
│ • AI Services   │    │ • Scheduler     │    │ • PostgreSQL    │
│ • Caching       │    │ • Processor     │    │ • Migrations    │
│ • Repositories  │    │ • Notifications │    │ • Indexes       │
└─────────────────┘    └─────────────────┘    └─────────────────┘
```

### Domain Model

#### Core Entities

**WeeklyAssessment**

- Represents a single week's assessment session
- Tracks status (Pending, InProgress, Completed, Expired)
- Contains conversation messages and analysis results

**ConversationMessage**

- Individual messages in the chatbot conversation
- Supports different message types (Question, Response, Acknowledgment)
- Maintains conversation flow and sequence

**AssessmentAnalysis**

- AI-generated analysis of user responses
- Includes mood score, themes, challenges, and sentiment
- Provides confidence levels for analysis accuracy

**GeneratedAdvice**

- Personalized recommendations based on analysis
- Categorized by domain (Mood, Health, Productivity, etc.)
- Trackable status (Pending, InProgress, Completed)

## Chatbot Conversation Flow

### Assessment Categories

The chatbot guides users through four main categories:

1. **Achievements** 🏆

   - Recent accomplishments
   - Completed goals
   - Positive experiences

2. **Mood** 😊

   - Emotional state
   - Energy levels
   - Overall well-being

3. **Challenges** 🎯

   - Obstacles encountered
   - Difficulties faced
   - Areas for improvement

4. **Future** 🚀
   - Goals for next week
   - Areas of focus
   - Planned improvements

### Conversation Example

```
Bot: Hi! Welcome to your weekly check-in. Ready to get started?

Bot: What was your biggest win this week?
User: I completed my fitness goals by working out 5 times and finished a major project at work.

Bot: That's fantastic! It's wonderful to hear about your success.

Bot: How did you feel most days this week?
User: I felt energetic and positive most days. There were a couple of stressful moments at work, but overall my energy level was high.

Bot: Thank you for sharing how you've been feeling.

Bot: Did you encounter any challenges with your habits?
User: I struggled a bit with time management. There were moments when I felt overwhelmed with my workload.

Bot: I understand that sounds challenging.

Bot: What's one thing you'd like to improve next week?
User: I want to improve my work-life balance by setting better boundaries with work hours.

Bot: That's a thoughtful goal for moving forward. Thank you for completing your weekly assessment! I'm now analyzing your responses to create personalized advice for you.
```

## AI Analysis Engine

### Analysis Components

#### Sentiment Analysis

- **Positive Sentiment**: Identifies uplifting and optimistic language
- **Negative Sentiment**: Detects challenging or difficult experiences
- **Neutral Sentiment**: Recognizes balanced or factual statements
- **Confidence Level**: Measures analysis reliability (0-1 scale)

#### Mood Scoring

- **Scale**: 1-10 (1 = Very Low, 10 = Excellent)
- **Algorithm**: Weighted sentiment analysis with keyword detection
- **Factors**: Positive/negative word frequency, context, and intensity

#### Theme Extraction

- **Keyword Analysis**: Identifies recurring topics and interests
- **Frequency Scoring**: Ranks themes by mention frequency
- **Categories**: Exercise, work, relationships, learning, creativity, etc.

#### Challenge Identification

- **Categories**:
  - Time Management
  - Motivation
  - Health
  - Resources
  - Social
  - Environmental
- **Severity Scoring**: 0-1 scale based on language intensity

### Analysis Example

```json
{
  "moodScore": 7.5,
  "confidenceLevel": 0.85,
  "sentiment": {
    "positive": 0.65,
    "neutral": 0.25,
    "negative": 0.1
  },
  "extractedThemes": ["fitness", "work", "project management", "energy"],
  "challenges": [
    {
      "description": "Time management issues",
      "category": "TimeManagement",
      "severity": 0.6
    }
  ],
  "achievements": ["Completed fitness goals", "Finished major work project"]
}
```

## Advice Generation

### Advice Types

1. **Actionable Tasks** 🎯

   - Specific actions to take
   - Clear timeframes
   - Measurable outcomes

2. **Motivational Tips** 💪

   - Encouragement and support
   - Positive reinforcement
   - Confidence building

3. **Habit Suggestions** 🔄

   - New habits to develop
   - Existing habits to modify
   - Routine optimizations

4. **Reflection Prompts** 🤔
   - Questions for self-reflection
   - Mindfulness exercises
   - Awareness building

### Advice Categories

- **Mood** 😊: Emotional well-being and mental health
- **Health** 🏃: Physical wellness and fitness
- **Productivity** 📈: Work efficiency and time management
- **Relationships** 👥: Social connections and communication
- **Personal Growth** 🌱: Learning and self-development

### Advice Example

```json
{
  "title": "Time Management Strategy",
  "type": "ActionableTask",
  "category": "Productivity",
  "content": "Time challenges are common but manageable with the right approach. Consider breaking tasks into smaller chunks and using time-blocking techniques.",
  "actionableTask": "Try the Pomodoro Technique: work for 25 minutes, then take a 5-minute break.",
  "dueDate": "2024-01-15T00:00:00Z",
  "status": "Pending"
}
```

## API Documentation

### Authentication

All endpoints require JWT authentication:

```http
Authorization: Bearer <jwt_token>
```

### Assessment Endpoints

#### Start Assessment

```http
POST /api/assessments/start
Content-Type: application/json

{
  "userId": "uuid",
  "weekStartDate": "2024-01-08T00:00:00Z"
}
```

**Response:**

```json
{
  "assessmentId": "uuid",
  "greetingMessage": "Hi! Welcome to your weekly check-in...",
  "firstQuestion": "What was your biggest win this week?",
  "suggestedResponses": [
    "I completed my daily exercise routine",
    "I finished an important project at work"
  ],
  "weekStartDate": "2024-01-08T00:00:00Z",
  "weekEndDate": "2024-01-14T00:00:00Z"
}
```

#### Send Message

```http
POST /api/assessments/{assessmentId}/message
Content-Type: application/json

{
  "assessmentId": "uuid",
  "userId": "uuid",
  "message": "I had a great week! I accomplished my fitness goals."
}
```

**Response:**

```json
{
  "botResponse": "That's fantastic! It's wonderful to hear about your success.\n\nHow did you feel most days this week?",
  "isAssessmentComplete": false,
  "conversationProgress": 25,
  "suggestedResponses": [
    "I felt energetic and positive most days",
    "I had some ups and downs but overall okay"
  ]
}
```

#### Complete Assessment

```http
POST /api/assessments/{assessmentId}/complete
Content-Type: application/json

{
  "assessmentId": "uuid",
  "userId": "uuid"
}
```

**Response:**

```json
{
  "completionMessage": "Great job completing your assessment! Your mood score of 7.5/10 shows you're in a great place.",
  "moodScore": 7.5,
  "extractedThemes": ["fitness", "work", "productivity"],
  "generatedAdvice": [
    "Time Management Strategy",
    "Keep Up the Great Energy!",
    "Celebrate Your Wins!"
  ]
}
```

### Scoreboard Endpoints

#### Get Scoreboard

```http
GET /api/scoreboard?weeksBack=12
```

**Response:**

```json
{
  "totalAssessments": 12,
  "completedAssessments": 10,
  "completionRate": 0.83,
  "currentStreak": 3,
  "longestStreak": 5,
  "averageMoodScore": 7.2,
  "moodTrend": "improving",
  "topThemes": ["exercise", "work", "learning"],
  "commonChallenges": ["time management", "motivation"],
  "weeklyTrends": [
    {
      "weekStartDate": "2024-01-01T00:00:00Z",
      "moodScore": 6.8,
      "completionStatus": "Completed"
    }
  ]
}
```

#### Get Assessment History

```http
GET /api/assessments/history?page=1&pageSize=10
```

**Response:**

```json
{
  "items": [
    {
      "id": "uuid",
      "weekStartDate": "2024-01-08T00:00:00Z",
      "status": "Completed",
      "moodScore": 7.5,
      "completedAt": "2024-01-10T14:30:00Z",
      "themes": ["fitness", "work"]
    }
  ],
  "totalCount": 25,
  "page": 1,
  "pageSize": 10,
  "totalPages": 3
}
```

### Advice Endpoints

#### Get Active Advice

```http
GET /api/advice/active
```

**Response:**

```json
[
  {
    "id": "uuid",
    "title": "Time Management Strategy",
    "type": "ActionableTask",
    "category": "Productivity",
    "content": "Consider breaking tasks into smaller chunks...",
    "actionableTask": "Try the Pomodoro Technique...",
    "status": "Pending",
    "dueDate": "2024-01-15T00:00:00Z",
    "createdAt": "2024-01-10T14:30:00Z"
  }
]
```

#### Update Advice Status

```http
PUT /api/advice/{adviceId}/status
Content-Type: application/json

{
  "adviceId": "uuid",
  "userId": "uuid",
  "status": "Completed"
}
```

#### Get Advice History

```http
GET /api/advice?page=1&pageSize=20&status=Completed&category=Productivity
```

## Scoreboard Metrics

### Core Metrics

- **Total Assessments**: Number of assessments created
- **Completed Assessments**: Number of assessments finished
- **Completion Rate**: Percentage of assessments completed
- **Current Streak**: Consecutive weeks with completed assessments
- **Longest Streak**: Maximum consecutive completion streak

### Mood Analytics

- **Average Mood Score**: Mean mood score across all assessments
- **Mood Trend**: Direction of mood change (improving/declining/stable)
- **Mood Distribution**: Breakdown by mood categories (Excellent/Good/Fair/Poor)

### Theme Analysis

- **Top Themes**: Most frequently mentioned topics
- **Theme Frequencies**: Count of mentions per theme
- **Theme Trends**: How themes change over time

### Challenge Insights

- **Common Challenges**: Most frequently identified obstacles
- **Challenge Categories**: Distribution by challenge type
- **Challenge Resolution**: Progress on addressing challenges

## Setup Instructions

### Prerequisites

- .NET 9.0 SDK
- PostgreSQL 13+
- Redis (optional, for distributed caching)

### Installation

1. **Clone the repository**

   ```bash
   git clone <repository-url>
   cd personal-development-tool
   ```

2. **Configure database**

   ```bash
   # Update connection string in appsettings.json
   "ConnectionStrings": {
     "Database": "Host=localhost;Database=PersonalDevDb;Username=your_user;Password=your_password"
   }
   ```

3. **Run migrations**

   ```bash
   dotnet ef database update --project src/Infrastructure --startup-project src/Web.Api
   ```

4. **Install dependencies**

   ```bash
   dotnet restore
   ```

5. **Run the application**
   ```bash
   dotnet run --project src/Web.Api
   ```

### Configuration

#### appsettings.json

```json
{
  "ConnectionStrings": {
    "Database": "Host=localhost;Database=PersonalDevDb;Username=user;Password=pass"
  },
  "Jwt": {
    "Secret": "your-secret-key-here",
    "Issuer": "PersonalDevTool",
    "Audience": "PersonalDevTool",
    "ExpirationMinutes": 60
  },
  "Assessment": {
    "ExpirationDays": 14,
    "MaxMessagesPerAssessment": 50,
    "DefaultWeeksBack": 12
  },
  "AI": {
    "CacheExpirationHours": 24,
    "ConfidenceThreshold": 0.7,
    "MaxThemes": 5
  }
}
```

### Environment Variables

```bash
# Database
DATABASE_URL=postgresql://user:pass@localhost:5432/personaldevdb

# JWT
JWT_SECRET=your-jwt-secret-key
JWT_ISSUER=PersonalDevTool
JWT_AUDIENCE=PersonalDevTool

# Assessment Settings
ASSESSMENT_EXPIRATION_DAYS=14
MAX_MESSAGES_PER_ASSESSMENT=50

# AI Settings
AI_CACHE_EXPIRATION_HOURS=24
AI_CONFIDENCE_THRESHOLD=0.7

# Performance
ENABLE_CACHING=true
CACHE_EXPIRATION_MINUTES=15
ENABLE_COMPRESSION=true
```

## Development Guide

### Adding New Question Categories

1. **Update ChatbotService**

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

2. **Add Question Templates**

   ```csharp
   private static readonly Dictionary<string, List<string>> QuestionTemplates = new()
   {
       ["new_category"] = new()
       {
           "Your new question here?",
           "Another question for this category?"
       }
   };
   ```

3. **Add Acknowledgment Templates**
   ```csharp
   private static readonly Dictionary<string, List<string>> AcknowledgmentTemplates = new()
   {
       ["new_category"] = new()
       {
           "Thank you for sharing that information.",
           "I appreciate your response."
       }
   };
   ```

### Extending AI Analysis

1. **Add New Analysis Method**

   ```csharp
   public async Task<NewAnalysisResult> AnalyzeNewAspectAsync(
       string text,
       CancellationToken cancellationToken = default)
   {
       // Implementation here
   }
   ```

2. **Update Analysis Entity**

   ```csharp
   public class AssessmentAnalysis
   {
       // Add new property
       public NewAnalysisResult NewAspect { get; set; }
   }
   ```

3. **Update Database Migration**
   ```csharp
   migrationBuilder.AddColumn<string>(
       name: "new_aspect",
       table: "assessment_analyses",
       type: "jsonb",
       nullable: true);
   ```

### Creating Custom Advice Generators

1. **Implement Advice Generator**

   ```csharp
   public class CustomAdviceGenerator : IAdviceGenerator
   {
       public Task<List<GeneratedAdvice>> GenerateAdviceAsync(
           AssessmentAnalysis analysis,
           Guid assessmentId,
           CancellationToken cancellationToken = default)
       {
           // Custom advice generation logic
       }
   }
   ```

2. **Register in DI Container**
   ```csharp
   services.AddScoped<IAdviceGenerator, CustomAdviceGenerator>();
   ```

## Testing

### Running Tests

```bash
# Unit tests
dotnet test tests/Domain.UnitTests
dotnet test tests/Application.UnitTests

# Integration tests
dotnet test tests/Web.Api.IntegrationTests

# All tests
dotnet test
```

### Test Coverage

- **Domain Layer**: 95%+ coverage on entities and business logic
- **Application Layer**: 90%+ coverage on handlers and services
- **Integration Tests**: End-to-end workflow coverage

### Performance Tests

```bash
# Run performance tests
dotnet test tests/Web.Api.IntegrationTests --filter "Category=Performance"
```

## Monitoring and Observability

### Logging

The system uses structured logging with Serilog:

```json
{
  "timestamp": "2024-01-10T14:30:00Z",
  "level": "Information",
  "message": "Assessment completed successfully",
  "properties": {
    "AssessmentId": "uuid",
    "UserId": "uuid",
    "MoodScore": 7.5,
    "ElapsedMs": 1250
  }
}
```

### Metrics

Key metrics to monitor:

- **Response Times**: API endpoint performance
- **Assessment Completion Rate**: User engagement
- **AI Analysis Accuracy**: Confidence levels
- **Cache Hit Rates**: Performance optimization effectiveness
- **Error Rates**: System reliability

### Health Checks

```http
GET /health
```

**Response:**

```json
{
  "status": "Healthy",
  "checks": {
    "database": "Healthy",
    "cache": "Healthy",
    "ai_service": "Healthy"
  },
  "duration": "00:00:00.1234567"
}
```

## Troubleshooting

### Common Issues

#### Assessment Not Starting

- **Cause**: Duplicate assessment for the same week
- **Solution**: Check for existing assessments before creating new ones

#### AI Analysis Failing

- **Cause**: Insufficient user response data
- **Solution**: Ensure conversation has responses in all categories

#### Slow Performance

- **Cause**: Missing database indexes or cache misses
- **Solution**: Check query execution plans and cache hit rates

#### Conversation Flow Issues

- **Cause**: Message sequence problems
- **Solution**: Verify message ordering and sequence numbers

### Debug Endpoints

```http
# Get assessment details with full conversation
GET /api/assessments/{id}/debug

# Get AI analysis debug information
GET /api/assessments/{id}/analysis/debug

# Get cache statistics
GET /api/debug/cache-stats
```

## Contributing

### Code Style

- Follow C# coding conventions
- Use meaningful variable and method names
- Add XML documentation for public APIs
- Write unit tests for new features

### Pull Request Process

1. Create feature branch from main
2. Implement changes with tests
3. Update documentation
4. Submit pull request with description
5. Address review feedback
6. Merge after approval

### Architecture Guidelines

- Follow Clean Architecture principles
- Use CQRS pattern for commands and queries
- Implement proper error handling
- Add performance optimizations
- Maintain backward compatibility

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Support

For questions or issues:

1. Check the troubleshooting guide
2. Search existing issues
3. Create a new issue with details
4. Contact the development team

---

_Last updated: January 2024_
