# Web Application

Welcome! This is a template to help you build web applications using good programming practices.

## What is this project?

This is like a starter kit for building web apps. Think of it as a foundation that already has the basic structure set up for you, so you don't have to start from scratch.

## What's included?

### The Main Parts:

- **Domain**: This is where you define what your app is about (like users, products, orders)
- **Application**: This handles the business logic (what happens when someone clicks a button)
- **Infrastructure**: This connects to databases and external services
- **Web API**: This is how other apps or websites can talk to your app

### Helpful Tools Already Set Up:

- **Database**: A place to store your data (using PostgreSQL)
- **Logging**: Keeps track of what happens in your app (helpful for finding problems)
- **Authentication**: Handles user login and security
- **Testing**: Makes sure your code works correctly

## How to get started?

1. **Prerequisites** (things you need installed):

   - .NET 8 or newer
   - Docker (for running the database)

2. **Running the project**:

   ```bash
   # Start the database
   docker-compose up -d

   # Run the application
   dotnet run --project src/Web.Api
   ```

3. **View logs** (see what's happening):
   - Open your browser and go to: http://localhost:8081

## Project Structure (Simplified)

```
src/
├── Domain/          # Your business rules and data models
├── Application/     # What your app can do (features)
├── Infrastructure/  # Database and external connections
└── Web.Api/        # The web interface

tests/              # Code that checks if everything works
docs/               # Documentation and guides
```

## What can I learn from this?

- How to organize code in a clean way
- How to work with databases
- How to handle user authentication
- How to write tests for your code
- How to log what happens in your app

## Need help?

- Check the `docs/` folder for more detailed guides
- Look at the code examples in each folder
- The tests show you how different parts work

Happy coding! 🚀
