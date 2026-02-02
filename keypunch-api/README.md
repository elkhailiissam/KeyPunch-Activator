# KeyPunch Activator API

Backend API for KeyPunch Activator using Node.js, Express, and MongoDB.

## Features

- Encrypted API communication (AES-256-GCM)
- Credit-based activation system
- Delivery token tracking
- Activation logging
- API key management
- Rate limiting

## Prerequisites

- Node.js 18 or higher
- MongoDB database (local or Atlas)

## Installation

1. Install dependencies:
```bash
npm install
```

2. Set up environment variables (create `.env` file):
```env
MONGODB_URI=mongodb://localhost:27017/keypunch
PORT=3000
DELIVERY_TIMEOUT_MS=120000
NON_REPORTED_BAN_THRESHOLD=40
```

3. Run the server:
```bash
npm run dev  # Development with nodemon
# or
npm start    # Production
```

## API Endpoints

All endpoints require an API key in the `X-API-Key` header.

### Keys (Encrypted)

- `POST /api/keys/next/encrypted` - Get next available key (single-key delivery)
- `POST /api/keys/report/encrypted` - Report key usage result
- `POST /api/keys/add/encrypted` - Add new keys
- `POST /api/keys/encrypted` - Get all active keys (bulk)

### Authentication

- `POST /api/auth/generate` - Generate new API key
- `GET /api/auth/list` - List all API keys
- `POST /api/auth/deactivate/:keyId` - Deactivate API key

### Statistics

- `GET /api/stats` - Get usage statistics
- `GET /api/stats/credits` - Get credits for authenticated API key

### Logs (Encrypted)

- `POST /api/logs/store/encrypted` - Store activation log
- `POST /api/logs/fetch/encrypted` - Fetch activation logs
- `POST /api/logs/report/encrypted` - Report log issue

## Generate API Key

```bash
curl -X POST http://localhost:3000/api/auth/generate \
  -H "Content-Type: application/json" \
  -d '{"name": "My API Key"}'
```

Save the returned `apiKey` - it's only shown once!

## Project Structure

```
keypunch-api/
├── server.js           # Main server file
├── routes/             # API route handlers
│   ├── keys.js        # Key management endpoints
│   ├── auth.js        # API key management
│   ├── stats.js       # Statistics endpoints
│   └── logs.js        # Logging endpoints
├── models/             # MongoDB models
│   ├── ApiKey.js
│   ├── Key.js
│   ├── Usage.js
│   ├── Delivery.js
│   ├── ActivationLog.js
│   └── LogReport.js
├── middleware/         # Express middleware
│   ├── auth.js        # API key authentication
│   └── decrypt.js     # Request/response encryption
└── scripts/           # Utility scripts
    └── seed-keys.js   # Seed keys into database
```

## Security

- All key-related endpoints use AES-256-GCM encryption
- API keys are hashed using bcrypt
- Rate limiting: 100 requests per 15 minutes per IP
- Delivery tokens expire after 2 minutes (configurable)
- Non-reported requests trigger bans after threshold

## License

See LICENSE file in the repository root.

