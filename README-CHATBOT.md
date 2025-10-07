# Weekly Assessment Chatbot System

## Overview

The Weekly Assessment Chatbot is an intelligent conversational system integrated into the Personal Development Tracker. It conducts weekly self-assessment sessions with users, analyzes their responses using AI, and provides personalized motivational advice and actionable tasks.

## Features

### 🤖 Interactive Chatbot

- Natural conversation flow with structured questions
- Covers achievements, mood, challenges, and future goals
- Contextual follow-up questions based on user responses
- Support for editing previous responses

### 🧠 AI-Powered Analysis

- Sentiment analysis of user responses
- Mood score calculation (1-10 scale)
- Theme extraction and pattern recognition
- Challenge categorization and severity assessment
- Confidence scoring for analysis reliability

### 💡 Personalized Advice Generation

- Motivational tips based on mood and achievements
- Actionable tasks with specific timeframes
- Habit suggestions integrated with existing tracker
- Categorized advice (mood, habits, health, productivity)

### 📊 Dynamic Scoreboard

- Weekly progress visualization
- Trend analysis across multiple weeks
- Comparison charts for different domains
- Achievement tracking and streak monitoring

### 📚 Historical Review

- Complete conversation history
- Past advice and task completion tracking
- Progress comparison over time
- Searchable advice archive

## Architecture

The system follows Clean Architecture principles with these layers:

```
┌─────────────────────────────────────────┐
│              Web.Api Layer              │
│  Chatbot Endpoints, Assessment APIs     │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│           Application Layer             │
│  Commands, Queries, AI Services         │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│             Domain Layer                │
│  Entities, Value Objects, Events        │
└─────────────────────────────────────────┘
                    │
┌─────────────────────────────────────────┐
│         Infrastructure Layer            │
│  Database, AI Services, Background Jobs │
└─────────────────────────────────────────┘
```

## Domain Entities

### WeeklyAssessment

Core aggregate that manages the assessment lifecycle:

- Tracks assessment status (Pending → InProgress → Completed/Expired)
- Contains conversation messages and analysis results
- Manages generated advice and tasks

### ConversationMessage

Represents individual messages in the chatbot conversation:

- Supports different message types (BotQuestion, UserResponse, etc.)
- Maintains conversation sequence and categorization
- Timestamps for conversation flow analysis

### AssessmentAnalysis

AI analysis results of user responses:

- Mood score (1-10) and confidence level (0-1)
- Extracted themes and identified challenges
- Sentiment analysis with positive/neutral/negative scores
- Achievement recognition and categorization

### GeneratedAdvice

Personalized recommendations and tasks:

- Different advice types (MotivationalTip, ActionableTask, etc.)
- Categorized by domain (Mood, Habits, Health, Productivity)
- Status tracking (Active, Completed, Dismissed, Expired)
- Due dates for actionable tasks

## Assessment Categories

The chatbot covers four main areas in each weekly assessment:

### 1. Achievements & Wins

- "What was your biggest win this week?"
- "What accomplishment are you most proud of?"
- "Did you reach any important milestones?"

### 2. Mood & Feelings

- "How did you feel most days this week?"
- "What emotions came up most frequently?"
- "Were there any particularly good or challenging days?"

### 3. Challenges & Setbacks

- "Did you encounter any challenges with your habits?"
- "What obstacles got in your way this week?"
- "Is there anything you wish had gone differently?"

### 4. Future Focus

- "What's one thing you'd like to improve next week?"
- "What are you looking forward to?"
- "How can you build on this week's successes?"

## AI Analysis Components

### Sentiment Analysis

- Analyzes emotional tone of responses
- Calculates positive, neutral, and negative sentiment scores
- Determines overall sentiment classification

### Theme Extraction

- Identifies recurring topics and patterns
- Uses keyword frequency and semantic analysis
- Tracks themes across multiple weeks for trends

### Challenge Categorization

- Classifies challenges into categories:
  - Motivation
  - Time Management
  - Resources
  - Health
  - Social
  - Environmental
  - Other

### Mood Score Calculation

- Combines sentiment analysis with explicit mood indicators
- Considers context and response patterns
- Provides confidence level for the calculated score

## Advice Generation Rules

The AI generates personalized advice based on analysis results:

### High Mood + Habit Success

- Reinforcement and expansion advice
- Suggestions for new challenges
- Recognition of positive patterns

### Low Mood + Habit Struggles

- Supportive and simplified tasks
- Focus on small, achievable wins
- Gentle motivation and encouragement

### Mixed Results

- Balanced approach with specific improvements
- Address both strengths and challenges
- Practical next steps

### Recurring Themes

- Targeted advice for persistent patterns
- Long-term strategy suggestions
- Resource recommendations

## Database Schema

### WeeklyAssessments Table

```sql
CREATE TABLE WeeklyAssessments (
    Id UUID PRIMARY KEY,
    UserId UUID NOT NULL REFERENCES Users(Id),
    WeekStartDate DATE NOT NULL,
    CreatedAt TIMESTAMP NOT NULL,
    CompletedAt TIMESTAMP NULL,
    Status INTEGER NOT NULL,
    UNIQUE(UserId, WeekStartDate)
);
```

### ConversationMessages Table

```sql
CREATE TABLE ConversationMessages (
    Id UUID PRIMARY KEY,
    AssessmentId UUID NOT NULL REFERENCES WeeklyAssessments(Id),
    Type INTEGER NOT NULL,
    Content TEXT NOT NULL,
    Timestamp TIMESTAMP NOT NULL,
    QuestionCategory VARCHAR(50),
    SequenceNumber INTEGER NOT NULL
);
```

### AssessmentAnalyses Table

```sql
CREATE TABLE AssessmentAnalyses (
    Id UUID PRIMARY KEY,
    AssessmentId UUID NOT NULL REFERENCES WeeklyAssessments(Id),
    MoodScore DECIMAL(3,2) NOT NULL,
    ConfidenceLevel DECIMAL(3,2) NOT NULL,
    ExtractedThemes JSONB DEFAULT '[]',
    Challenges JSONB DEFAULT '[]',
    Achievements JSONB DEFAULT '[]',
    SentimentData JSONB NOT NULL,
    AnalyzedAt TIMESTAMP NOT NULL
);
```

### GeneratedAdvice Table

```sql
CREATE TABLE GeneratedAdvice (
    Id UUID PRIMARY KEY,
    AssessmentId UUID NOT NULL REFERENCES WeeklyAssessments(Id),
    Type INTEGER NOT NULL,
    Category INTEGER NOT NULL,
    Title VARCHAR(200) NOT NULL,
    Content TEXT NOT NULL,
    ActionableTask TEXT NULL,
    TaskDueDate TIMESTAMP NULL,
    Status INTEGER NOT NULL,
    GeneratedAt TIMESTAMP NOT NULL,
    CompletedAt TIMESTAMP NULL
);
```

## API Endpoints

### Assessment Management

- `POST /api/assessments/start` - Start new weekly assessment
- `POST /api/assessments/{id}/message` - Send message to chatbot
- `GET /api/assessments/{id}` - Get assessment details
- `POST /api/assessments/{id}/complete` - Complete assessment

### Scoreboard & Analytics

- `GET /api/scoreboard` - Get user's scoreboard data
- `GET /api/scoreboard/trends` - Get trend analysis
- `GET /api/assessments/history` - Get assessment history

### Advice Management

- `GET /api/advice` - Get user's advice history
- `PUT /api/advice/{id}/status` - Update advice status
- `GET /api/advice/active` - Get active tasks

## Example Chatbot Dialog

```
Bot: Hi! Welcome to your weekly check-in. I'm here to help you reflect on your week and plan for success ahead. Ready to get started?

User: Yes, I'm ready!

Bot: Great! Let's start with the positive. What was your biggest win this week?

User: I managed to stick to my morning exercise routine for 5 days straight, which is a personal record for me.

Bot: That's fantastic! Consistency with morning exercise is challenging but so rewarding. How did maintaining this routine make you feel throughout the week?

User: I felt more energetic and focused during the day. It really set a positive tone.

Bot: Wonderful! Now, let's talk about any challenges. Did you encounter any obstacles with your habits or goals this week?

User: I struggled with my reading habit. I only managed to read twice instead of my goal of daily reading.

Bot: I understand. Reading daily can be tough to maintain. What do you think got in the way of your reading routine?

User: Mostly time management. By evening I was too tired, and mornings were taken up by exercise.

Bot: That makes sense. What's one thing you'd like to improve or focus on next week?

User: I'd like to find a better time slot for reading, maybe during lunch breaks.

Bot: Excellent idea! Thank you for sharing. I'm now analyzing your responses to create personalized advice for you...

[Analysis Complete]

Bot: Based on our conversation, here's what I've prepared for you:

**Motivational Tip:** Your 5-day exercise streak shows incredible dedication! This consistency is building a strong foundation for lasting change.

**Actionable Task:** Try reading for just 10 minutes during your lunch break tomorrow. Start small to build the habit.

**Habit Suggestion:** Consider audiobooks during your commute or while doing chores to increase your reading time.

Your mood score this week: 8/10 - You're doing great! Keep building on these positive patterns.
```

## Setup Instructions

### Prerequisites

- .NET 9.0 SDK
- PostgreSQL database
- Entity Framework Core tools

### Installation

1. **Clone the repository**

   ```bash
   git clone <repository-url>
   cd personal-development-tracker
   ```

2. **Install dependencies**

   ```bash
   dotnet restore
   ```

3. **Configure database**
   Update connection string in `appsettings.json`:

   ```json
   {
     "ConnectionStrings": {
       "Database": "Host=localhost;Database=PersonalDevTracker;Username=your_user;Password=your_password"
     }
   }
   ```

4. **Run migrations**

   ```bash
   dotnet ef database update --project src/Infrastructure --startup-project src/Web.Api
   ```

5. **Start the application**
   ```bash
   dotnet run --project src/Web.Api
   ```

### Testing the Chatbot

1. **Register a user**

   ```bash
   curl -X POST https://localhost:7000/users/register \
     -H "Content-Type: application/json" \
     -d '{
       "email": "test@example.com",
       "password": "TestPassword123!",
       "firstName": "Test",
       "lastName": "User"
     }'
   ```

2. **Login and get token**

   ```bash
   curl -X POST https://localhost:7000/users/login \
     -H "Content-Type: application/json" \
     -d '{
       "email": "test@example.com",
       "password": "TestPassword123!"
     }'
   ```

3. **Start an assessment**

   ```bash
   curl -X POST https://localhost:7000/api/assessments/start \
     -H "Authorization: Bearer YOUR_TOKEN" \
     -H "Content-Type: application/json" \
     -d '{"userId": "YOUR_USER_ID"}'
   ```

4. **Send messages to chatbot**

   ```bash
   curl -X POST https://localhost:7000/api/assessments/{assessmentId}/message \
     -H "Authorization: Bearer YOUR_TOKEN" \
     -H "Content-Type: application/json" \
     -d '{
       "userId": "YOUR_USER_ID",
       "message": "I had a great week with my exercise routine!"
     }'
   ```

5. **View scoreboard**
   ```bash
   curl -X GET https://localhost:7000/api/scoreboard?userId=YOUR_USER_ID \
     -H "Authorization: Bearer YOUR_TOKEN"
   ```

## Development Status

### ✅ Completed

- Domain entities and value objects
- Domain events and error definitions
- Database schema design
- Architecture documentation

### 🚧 In Progress

- AI analysis services
- Chatbot conversation engine
- Application layer commands and queries

### 📋 Planned

- API endpoints implementation
- Background job scheduling
- Integration with existing habit tracker
- Comprehensive testing suite
- Performance optimizations

## Contributing

1. Follow Clean Architecture principles
2. Write comprehensive unit tests
3. Use domain-driven design patterns
4. Maintain proper error handling
5. Document new features and APIs

## License

This project is part of the Personal Development Tracker application and follows the same licensing terms.
