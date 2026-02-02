# KeyPunch Activator Website

A full-stack web application for managing Windows activation services, built with React, TypeScript, Express, and PostgreSQL.

## Features

- Modern React frontend with TypeScript
- Express.js backend API
- PostgreSQL database with Drizzle ORM
- Session-based authentication
- Real-time updates via WebSocket
- Responsive UI with Tailwind CSS
- Component library with Radix UI

## Tech Stack

### Frontend
- React 19
- TypeScript
- Vite
- Tailwind CSS
- Radix UI components
- React Query
- Wouter (routing)

### Backend
- Express.js
- TypeScript
- PostgreSQL with Drizzle ORM
- Passport.js (authentication)
- Express Session
- WebSocket support

## Prerequisites

- Node.js 20 or higher
- PostgreSQL database
- npm or yarn

## Installation

1. Clone the repository
2. Install dependencies:

   ```bash
   npm install
   ```

3. Set up environment variables (create a `.env` file):

   ```env
   DATABASE_URL=postgresql://user:password@localhost:5432/dbname
   SESSION_SECRET=your-session-secret
   PORT=5000
   NODE_ENV=development
   ```

4. Set up the database:

   ```bash
   npm run db:push
   ```

## Development

### Start development server

```bash
npm run dev
```

This starts both the client (Vite dev server on port 5000) and the backend server.

### Start client only

```bash
npm run dev:client
```

### Type checking

```bash
npm run check
```

## Building

Build the application for production:

```bash
npm run build
```

The built files will be in the `dist/` directory.

## Production

Start the production server:

```bash
npm start
```

## Project Structure

```
KeyPunch_Activator_Website/
├── client/              # React frontend application
│   └── src/
│       ├── components/  # React components
│       ├── pages/       # Page components
│       └── ...
├── server/              # Express backend
│   ├── Services/        # Business logic services
│   ├── Middleware/      # Express middleware
│   ├── Routes/          # API routes
│   └── index.ts         # Server entry point
├── shared/              # Shared code between client and server
│   └── Models/         # Shared data models
├── script/             # Build and utility scripts
└── drizzle.config.ts    # Drizzle ORM configuration
```

## Database

The project uses Drizzle ORM for database management. Schema migrations are handled via:

```bash
npm run db:push
```

## License

See LICENSE file in the repository root.

