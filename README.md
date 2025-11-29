# Task Tracker Application

A full-stack task tracking application with leave management system.

## Features
- User task management with categories
- Admin dashboard with reporting
- Leave request and approval system
- User management (admin)
- Category management
- Holiday tracking

## Tech Stack
- **Backend**: ASP.NET Core Web API
- **Frontend**: Angular 18
- **Database**: SQL Server with Entity Framework Core

## Getting Started

### Prerequisites
- .NET 8.0 SDK
- Node.js 18+
- SQL Server

### Backend Setup
```bash
cd TaskTracker.API
dotnet restore
dotnet ef database update
dotnet run
```

### Frontend Setup
```bash
cd task-tracker-ui
npm install
npm start
```

### Default Credentials
- Username: `admin`
- Password: `admin123`

## API Endpoints

### Authentication
- POST `/api/auth/login`
- POST `/api/auth/register`

### Tasks
- GET `/api/task` - Get user's tasks
- POST `/api/task` - Add task
- PUT `/api/task/{id}` - Update task
- DELETE `/api/task/{id}` - Delete task

### Leave Management
- GET `/api/leave/my-leaves` - Get user's leaves
- POST `/api/leave` - Apply for leave
- PUT `/api/leave/{id}` - Update leave
- DELETE `/api/leave/{id}` - Cancel leave

### Admin
- GET `/api/admin/users` - Get all users
- GET `/api/admin/leaves` - Get all leave requests
- PUT `/api/admin/leaves/{id}/approve` - Approve leave
- PUT `/api/admin/leaves/{id}/reject` - Reject leave

## License
MIT
