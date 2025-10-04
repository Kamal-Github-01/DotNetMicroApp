# Microservices Authentication with React

A complete microservices authentication system built with ASP.NET Core backend services and a React frontend. This project demonstrates JWT-based authentication, CORS configuration, and Docker containerization.

## 🏗️ Architecture

### Backend Services (ASP.NET Core)

1. **AuthServer** (Port 5000)
   - Handles user authentication
   - Issues JWT tokens
   - Endpoint: `POST /api/auth/login`

2. **ServiceA** (Port 5001)
   - Intermediary service
   - Communicates with ServiceB
   - Endpoint: `GET /call-serviceb`

3. **ServiceB** (Port 5002)
   - Protected resource service
   - Requires JWT authentication
   - Endpoint: `GET /api/order/secure-orders`

### Frontend (React)

- **React App** (Port 3000)
  - User interface for authentication
  - Communicates with backend services
  - Handles JWT token management

## 🚀 Features

- **JWT Authentication**: Secure token-based authentication
- **CORS Support**: Cross-origin requests enabled for React frontend
- **Docker Containerization**: All services containerized with Docker Compose
- **Microservices Architecture**: Loosely coupled services
- **Protected Resources**: Authorization-required endpoints
- **Modern React**: Built with React 18 and functional components

## 📋 Prerequisites

- [Docker](https://www.docker.com/get-started) and Docker Compose
- [Node.js](https://nodejs.org/) (for local React development)
- [.NET 8 SDK](https://dotnet.microsoft.com/download) (for local .NET development)

## 🛠️ Setup and Installation

### 1. Clone the Repository

```bash
git clone <repository-url>
cd MicroservicesAuthWithReact
```

### 2. Start Backend Services

```bash
# Start all microservices using Docker Compose
docker-compose up --build -d

# Check services are running
docker-compose ps
```

### 3. Start React Frontend

```bash
# Navigate to React app directory
cd react-app

# Install dependencies
npm install

# Start development server
npm start
```

The React app will be available at `http://localhost:3000`

## 🔧 Configuration

### JWT Configuration

The JWT tokens are signed with a 384-bit secret key configured in:

- **AuthServer**: `src/AuthServer/Controllers/AuthController.cs`
- **ServiceB**: `src/ServiceB/Program.cs`

### CORS Configuration

All backend services are configured to allow requests from `http://localhost:3000`:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactAppPolicy", policy =>
    {
        policy.WithOrigins("http://localhost:3000")
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});
```

### Authentication Credentials

Default login credentials:
- **Username**: `admin`
- **Password**: `password`

## 🔌 API Endpoints

### AuthServer (Port 5000)

- `POST /api/auth/login`
  ```json
  {
    "username": "admin",
    "password": "password"
  }
  ```
  
  Response:
  ```json
  {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
  }
  ```

### ServiceB (Port 5002)

- `GET /api/order/secure-orders`
  - Requires: `Authorization: Bearer <jwt-token>`
  - Response: `["Order1", "Order2"]`

## 🐳 Docker Services

The `docker-compose.yml` file defines:

- **authserver**: Authentication service (Port 5000)
- **servicea**: Intermediate service (Port 5001)
- **serviceb**: Orders service (Port 5002)

### Docker Commands

```bash
# Start services
docker-compose up -d

# View logs
docker-compose logs

# Stop services
docker-compose down

# Rebuild and start
docker-compose up --build -d
```

## 🧪 Testing

### Manual Testing

1. Open `http://localhost:3000`
2. Click "Login" button
3. Click "Fetch Orders" button (after successful login)

### API Testing with curl

```bash
# Login
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username": "admin", "password": "password"}'

# Fetch orders (replace TOKEN with actual JWT)
curl -H "Authorization: Bearer <TOKEN>" \
     http://localhost:5002/api/order/secure-orders
```

## 📁 Project Structure

```
MicroservicesAuthWithReact/
├── docker-compose.yml          # Docker services configuration
├── react-app/                  # React frontend
│   ├── src/
│   │   ├── App.js              # Main React component
│   │   └── index.js            # React entry point
│   ├── public/
│   │   └── index.html          # HTML template
│   └── package.json            # React dependencies
└── src/                        # Backend services
    ├── AuthServer/             # Authentication service
    │   ├── Controllers/
    │   │   └── AuthController.cs
    │   ├── Program.cs
    │   └── Dockerfile
    ├── ServiceA/               # Intermediate service
    │   ├── Program.cs
    │   └── Dockerfile
    └── ServiceB/               # Orders service
        ├── Controllers/
        │   └── OrderController.cs
        ├── Program.cs
        └── Dockerfile
```

## 🔒 Security Features

- **JWT Token Validation**: All protected endpoints validate JWT tokens
- **CORS Protection**: Only allows requests from authorized origins
- **Tenant-based Authorization**: ServiceB includes tenant-based access control
- **Secure Key Management**: Uses strong cryptographic keys for JWT signing

## 🚨 Troubleshooting

### Common Issues

1. **CORS Errors**
   - Ensure all backend services include CORS configuration
   - Check that React app origin is whitelisted

2. **JWT Validation Errors**
   - Verify JWT secret keys match between AuthServer and ServiceB
   - Ensure key length is at least 256 bits for HMAC-SHA256

3. **Docker Issues**
   - Run `docker-compose down && docker-compose up --build -d`
   - Check container logs: `docker-compose logs <service-name>`

4. **Port Conflicts**
   - Ensure ports 3000, 5000, 5001, 5002 are available
   - Modify port mappings in docker-compose.yml if needed

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Test thoroughly
5. Submit a pull request

## 📄 License

This project is open source and available under the [MIT License](LICENSE).

## 🙏 Acknowledgments

- Built with ASP.NET Core and React
- Uses JWT for authentication
- Containerized with Docker
- Configured for cross-origin requests