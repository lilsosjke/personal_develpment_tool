# Weekly Assessment Chatbot API Documentation

## Overview

The Weekly Assessment Chatbot API provides endpoints for managing self-assessment workflows, AI-powered conversation analysis, and personalized advice generation.

**Base URL**: `https://api.personaldev.com`  
**API Version**: `v1`  
**Authentication**: JWT Bearer Token

## Authentication

All API endpoints require authentication using JWT Bearer tokens.

### Getting a Token

```http
POST /users/login
Content-Type: application/json

{
  "email": "user@example.com",
  "password": "password123"
}
```

**Response:**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "refresh_token_here",
  "expiresIn": 3600,
  "user": {
    "id": "uuid",
    "email": "user@example.com",
    "firstName": "John",
    "lastName": "Doe"
  }
}
```

### Using the Token

Include the token in the Authorization header:

```http
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

## Assessment Endpoints

### Start Assessment

Creates a new weekly assessment session for the authenticated user.

```http
POST /api/assessments/start
```

**Request Body:**

```json
{
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "weekStartDate": "2024-01-08T00:00:00Z"
}
```

**Request Schema:**

- `userId` (string, uuid, required): ID of the user starting the assessment
- `weekStartDate` (string, date-time, required): Monday of the week being assessed

**Response (200 OK):**

```json
{
  "assessmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "greetingMessage": "Hi! Welcome to your weekly check-in. I'm here to help you reflect on your week and plan for success ahead. Ready to get started?",
  "firstQuestion": "What was your biggest win this week?",
  "suggestedResponses": [
    "I completed my daily exercise routine",
    "I finished an important project at work",
    "I learned something new",
    "I spent quality time with family"
  ],
  "weekStartDate": "2024-01-08T00:00:00Z",
  "weekEndDate": "2024-01-14T00:00:00Z"
}
```

**Error Responses:**

- `400 Bad Request`: Invalid request data
- `401 Unauthorized`: Missing or invalid authentication
- `409 Conflict`: Assessment already exists for this week

### Send Message

Sends a user message to the chatbot and receives the bot's response.

```http
POST /api/assessments/{assessmentId}/message
```

**Path Parameters:**

- `assessmentId` (string, uuid, required): ID of the assessment session

**Request Body:**

```json
{
  "assessmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "message": "I had a great week! I accomplished my fitness goals and finished an important project at work."
}
```

**Request Schema:**

- `assessmentId` (string, uuid, required): Assessment session ID
- `userId` (string, uuid, required): User ID
- `message` (string, required, max 2000 chars): User's response message

**Response (200 OK):**

```json
{
  "botResponse": "That's fantastic! It's wonderful to hear about your success.\n\nHow did you feel most days this week?",
  "isAssessmentComplete": false,
  "conversationProgress": 25,
  "suggestedResponses": [
    "I felt energetic and positive most days",
    "I had some ups and downs but overall okay",
    "I felt stressed but managed to cope",
    "I felt calm and balanced"
  ]
}
```

**Response Schema:**

- `botResponse` (string): The chatbot's response message
- `isAssessmentComplete` (boolean): Whether the conversation is complete
- `conversationProgress` (integer): Completion percentage (0-100)
- `suggestedResponses` (array of strings): Suggested response options

**Error Responses:**

- `400 Bad Request`: Invalid message content or assessment not in progress
- `401 Unauthorized`: User not authorized for this assessment
- `404 Not Found`: Assessment not found

### Get Assessment Details

Retrieves details of a specific assessment session.

```http
GET /api/assessments/{assessmentId}
```

**Path Parameters:**

- `assessmentId` (string, uuid, required): ID of the assessment session

**Response (200 OK):**

```json
{
  "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "weekStartDate": "2024-01-08T00:00:00Z",
  "status": "InProgress",
  "createdAt": "2024-01-10T09:00:00Z",
  "completedAt": null,
  "conversationProgress": 50,
  "messageCount": 6,
  "analysis": null
}
```

### Complete Assessment

Completes an assessment session and triggers AI analysis.

```http
POST /api/assessments/{assessmentId}/complete
```

**Path Parameters:**

- `assessmentId` (string, uuid, required): ID of the assessment session

**Request Body:**

```json
{
  "assessmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

**Response (200 OK):**

```json
{
  "completionMessage": "Great job completing your assessment! Your mood score of 7.5/10 shows you're in a great place. I'm particularly impressed by your achievement: 'Completed project successfully'. I've created some personalized advice and tasks to help you continue growing. Check your dashboard to see your recommendations!",
  "moodScore": 7.5,
  "extractedThemes": [
    "fitness",
    "work",
    "project management",
    "personal development"
  ],
  "generatedAdvice": [
    "Keep Up the Great Energy!",
    "Time Management Strategy",
    "Celebrate Your Wins!"
  ]
}
```

**Error Responses:**

- `400 Bad Request`: Conversation not complete or assessment not in progress
- `401 Unauthorized`: User not authorized for this assessment
- `404 Not Found`: Assessment not found

## Scoreboard Endpoints

### Get Scoreboard

Retrieves comprehensive metrics and analytics for the user's assessments.

```http
GET /api/scoreboard?weeksBack=12
```

**Query Parameters:**

- `weeksBack` (integer, optional, default: 12): Number of weeks to include in analysis

**Response (200 OK):**

```json
{
  "totalAssessments": 12,
  "completedAssessments": 10,
  "completionRate": 0.83,
  "currentStreak": 3,
  "longestStreak": 5,
  "averageMoodScore": 7.2,
  "moodTrend": "improving",
  "moodDistribution": {
    "Excellent": 4,
    "Good": 5,
    "Fair": 1,
    "Poor": 0
  },
  "topThemes": ["exercise", "work", "learning", "family", "creativity"],
  "themeFrequencies": {
    "exercise": 8,
    "work": 7,
    "learning": 5,
    "family": 4,
    "creativity": 3
  },
  "commonChallenges": ["time management", "work-life balance", "motivation"],
  "challengeCategories": {
    "TimeManagement": 6,
    "Motivation": 3,
    "Health": 2,
    "Social": 1
  },
  "weeklyTrends": [
    {
      "weekStartDate": "2024-01-01T00:00:00Z",
      "moodScore": 6.8,
      "completionStatus": "Completed"
    },
    {
      "weekStartDate": "2024-01-08T00:00:00Z",
      "moodScore": 7.5,
      "completionStatus": "Completed"
    }
  ],
  "monthlyProgress": [
    {
      "month": "2023-12",
      "averageMoodScore": 6.9,
      "completedAssessments": 4
    },
    {
      "month": "2024-01",
      "averageMoodScore": 7.3,
      "completedAssessments": 3
    }
  ]
}
```

### Get Assessment History

Retrieves paginated history of user's assessments.

```http
GET /api/assessments/history?page=1&pageSize=10&status=Completed
```

**Query Parameters:**

- `page` (integer, optional, default: 1): Page number
- `pageSize` (integer, optional, default: 20, max: 100): Items per page
- `status` (string, optional): Filter by status (Pending, InProgress, Completed, Expired)

**Response (200 OK):**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "weekStartDate": "2024-01-08T00:00:00Z",
      "weekEndDate": "2024-01-14T00:00:00Z",
      "status": "Completed",
      "moodScore": 7.5,
      "completedAt": "2024-01-10T14:30:00Z",
      "themes": ["fitness", "work", "productivity"],
      "adviceCount": 3
    }
  ],
  "totalCount": 25,
  "page": 1,
  "pageSize": 10,
  "totalPages": 3,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

## Advice Endpoints

### Get Active Advice

Retrieves current active advice items for the user.

```http
GET /api/advice/active
```

**Response (200 OK):**

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "assessmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "title": "Time Management Strategy",
    "type": "ActionableTask",
    "category": "Productivity",
    "content": "Time challenges are common but manageable with the right approach. Consider breaking tasks into smaller chunks and using time-blocking techniques.",
    "actionableTask": "Try the Pomodoro Technique: work for 25 minutes, then take a 5-minute break.",
    "status": "Pending",
    "dueDate": "2024-01-15T00:00:00Z",
    "createdAt": "2024-01-10T14:30:00Z",
    "updatedAt": "2024-01-10T14:30:00Z"
  }
]
```

### Update Advice Status

Updates the status of a specific advice item.

```http
PUT /api/advice/{adviceId}/status
```

**Path Parameters:**

- `adviceId` (string, uuid, required): ID of the advice item

**Request Body:**

```json
{
  "adviceId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "Completed"
}
```

**Request Schema:**

- `adviceId` (string, uuid, required): Advice item ID
- `userId` (string, uuid, required): User ID
- `status` (string, required): New status (Pending, InProgress, Completed, Dismissed)

**Response (200 OK):**

```json
{
  "success": true,
  "message": "Advice status updated successfully"
}
```

### Get Advice History

Retrieves paginated history of advice items with filtering options.

```http
GET /api/advice?page=1&pageSize=20&status=Completed&category=Productivity&type=ActionableTask
```

**Query Parameters:**

- `page` (integer, optional, default: 1): Page number
- `pageSize` (integer, optional, default: 20, max: 100): Items per page
- `status` (string, optional): Filter by status
- `category` (string, optional): Filter by category (Mood, Health, Productivity, Relationships, PersonalGrowth)
- `type` (string, optional): Filter by type (ActionableTask, MotivationalTip, HabitSuggestion, Reflection)

**Response (200 OK):**

```json
{
  "items": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "assessmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "title": "Time Management Strategy",
      "type": "ActionableTask",
      "category": "Productivity",
      "content": "Time challenges are common but manageable...",
      "actionableTask": "Try the Pomodoro Technique...",
      "status": "Completed",
      "dueDate": "2024-01-15T00:00:00Z",
      "createdAt": "2024-01-10T14:30:00Z",
      "completedAt": "2024-01-12T10:15:00Z"
    }
  ],
  "totalCount": 45,
  "page": 1,
  "pageSize": 20,
  "totalPages": 3,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

## Data Models

### Assessment Status Enum

- `Pending`: Assessment created but not started
- `InProgress`: User is actively completing the assessment
- `Completed`: Assessment finished and analyzed
- `Expired`: Assessment expired without completion

### Advice Type Enum

- `ActionableTask`: Specific task to complete
- `MotivationalTip`: Encouragement and motivation
- `HabitSuggestion`: Habit formation recommendation
- `Reflection`: Self-reflection prompt

### Advice Category Enum

- `Mood`: Emotional well-being and mental health
- `Health`: Physical wellness and fitness
- `Productivity`: Work efficiency and time management
- `Relationships`: Social connections and communication
- `PersonalGrowth`: Learning and self-development

### Advice Status Enum

- `Pending`: Advice created, not yet acted upon
- `InProgress`: User is working on the advice
- `Completed`: Advice successfully implemented
- `Dismissed`: User chose not to follow the advice

### Challenge Category Enum

- `TimeManagement`: Time-related challenges
- `Motivation`: Motivation and drive issues
- `Health`: Physical or mental health challenges
- `Resources`: Lack of tools, money, or materials
- `Social`: Relationship or social challenges
- `Environmental`: External environment issues
- `Other`: Uncategorized challenges

## Error Handling

### Error Response Format

All error responses follow a consistent format:

```json
{
  "type": "https://tools.ietf.org/html/rfc7231#section-6.5.1",
  "title": "Bad Request",
  "status": 400,
  "detail": "The request is invalid",
  "instance": "/api/assessments/start",
  "errors": {
    "weekStartDate": ["The week start date cannot be in the future"]
  }
}
```

### HTTP Status Codes

- `200 OK`: Request successful
- `201 Created`: Resource created successfully
- `400 Bad Request`: Invalid request data
- `401 Unauthorized`: Authentication required or invalid
- `403 Forbidden`: Access denied
- `404 Not Found`: Resource not found
- `409 Conflict`: Resource conflict (e.g., duplicate assessment)
- `422 Unprocessable Entity`: Validation errors
- `500 Internal Server Error`: Server error

### Common Error Scenarios

#### Assessment Errors

- `Assessments.NotFound`: Assessment with specified ID not found
- `Assessments.AlreadyExists`: Assessment already exists for the specified week
- `Assessments.InvalidStatus`: Assessment is not in the required status for the operation
- `Assessments.Expired`: Assessment has expired and cannot be modified
- `Assessments.ConversationNotComplete`: Conversation must be completed before finalizing

#### Chatbot Errors

- `Chatbot.MessageContentEmpty`: Message content cannot be empty
- `Chatbot.MessageTooLong`: Message exceeds maximum length (2000 characters)
- `Chatbot.ConversationTimeout`: Conversation has timed out due to inactivity
- `Chatbot.MaxMessagesExceeded`: Maximum number of messages per assessment exceeded

#### AI Analysis Errors

- `AIAnalysis.ServiceUnavailable`: AI analysis service is currently unavailable
- `AIAnalysis.InsufficientData`: Insufficient data for meaningful analysis
- `AIAnalysis.AnalysisTimeout`: AI analysis operation timed out

## Rate Limiting

API endpoints are rate-limited to ensure fair usage:

- **Assessment Operations**: 10 requests per minute per user
- **Message Sending**: 30 requests per minute per user
- **Scoreboard/History**: 60 requests per minute per user
- **Advice Operations**: 30 requests per minute per user

Rate limit headers are included in responses:

```http
X-RateLimit-Limit: 60
X-RateLimit-Remaining: 59
X-RateLimit-Reset: 1641811200
```

## Webhooks

### Assessment Completed Webhook

Triggered when an assessment is completed and analyzed.

**Payload:**

```json
{
  "event": "assessment.completed",
  "timestamp": "2024-01-10T14:30:00Z",
  "data": {
    "assessmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "weekStartDate": "2024-01-08T00:00:00Z",
    "moodScore": 7.5,
    "adviceCount": 3,
    "completedAt": "2024-01-10T14:30:00Z"
  }
}
```

### Advice Status Changed Webhook

Triggered when advice status is updated.

**Payload:**

```json
{
  "event": "advice.status_changed",
  "timestamp": "2024-01-12T10:15:00Z",
  "data": {
    "adviceId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "userId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "oldStatus": "InProgress",
    "newStatus": "Completed",
    "title": "Time Management Strategy"
  }
}
```

## SDK Examples

### JavaScript/TypeScript

```typescript
import { AssessmentClient } from "@personaldev/api-client";

const client = new AssessmentClient({
  baseUrl: "https://api.personaldev.com",
  apiKey: "your-api-key",
});

// Start assessment
const assessment = await client.assessments.start({
  userId: "user-id",
  weekStartDate: new Date("2024-01-08"),
});

// Send message
const response = await client.assessments.sendMessage(assessment.assessmentId, {
  message: "I had a great week!",
});

// Complete assessment
const completion = await client.assessments.complete(assessment.assessmentId);
```

### Python

```python
from personaldev_client import AssessmentClient
from datetime import datetime

client = AssessmentClient(
    base_url='https://api.personaldev.com',
    api_key='your-api-key'
)

# Start assessment
assessment = client.assessments.start(
    user_id='user-id',
    week_start_date=datetime(2024, 1, 8)
)

# Send message
response = client.assessments.send_message(
    assessment_id=assessment.assessment_id,
    message='I had a great week!'
)

# Complete assessment
completion = client.assessments.complete(assessment.assessment_id)
```

### C#

```csharp
using PersonalDev.ApiClient;

var client = new AssessmentClient(new AssessmentClientOptions
{
    BaseUrl = "https://api.personaldev.com",
    ApiKey = "your-api-key"
});

// Start assessment
var assessment = await client.Assessments.StartAsync(new StartAssessmentRequest
{
    UserId = Guid.Parse("user-id"),
    WeekStartDate = new DateTime(2024, 1, 8)
});

// Send message
var response = await client.Assessments.SendMessageAsync(assessment.AssessmentId, new SendMessageRequest
{
    Message = "I had a great week!"
});

// Complete assessment
var completion = await client.Assessments.CompleteAsync(assessment.AssessmentId);
```

## Testing

### Postman Collection

A Postman collection is available for testing the API:

```json
{
  "info": {
    "name": "Weekly Assessment Chatbot API",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "auth": {
    "type": "bearer",
    "bearer": [
      {
        "key": "token",
        "value": "{{jwt_token}}",
        "type": "string"
      }
    ]
  }
}
```

### Environment Variables

Set up these environment variables in Postman:

- `base_url`: API base URL
- `jwt_token`: Authentication token
- `user_id`: Test user ID
- `assessment_id`: Test assessment ID

## Changelog

### v1.0.0 (2024-01-10)

- Initial API release
- Assessment workflow endpoints
- AI analysis and advice generation
- Scoreboard and analytics
- Comprehensive error handling

---

_For additional support or questions, please contact the API team or refer to the main documentation._
