# Danesh School
### AI-Powered School Management & Learning Platform

<p align="center">
  <strong>Modern Education. Intelligent Management. Personalized Learning.</strong>
</p>

<p align="center">
  An enterprise-oriented, bilingual school management platform designed to bring academic administration, intelligent learning, and institutional operations together in one integrated ecosystem.
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-ASP.NET%20Core-512BD4?logo=dotnet&logoColor=white" />
  <img src="https://img.shields.io/badge/Frontend-React-61DAFB?logo=react&logoColor=black" />
  <img src="https://img.shields.io/badge/Mobile-React%20Native-20232A?logo=react" />
  <img src="https://img.shields.io/badge/Database-SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white" />
  <img src="https://img.shields.io/badge/Architecture-Multi--Tenant-blue" />
  <img src="https://img.shields.io/badge/AI-Learning%20Intelligence-8A2BE2" />
</p>

---

## Overview

**Danesh School** is a comprehensive Education Technology (EdTech) platform designed to modernize school administration and improve the learning experience for students, teachers, parents, and educational institutions.

The platform combines traditional School Management System (SMS) capabilities with SaaS architecture, intelligent learning assistance, analytics, and cross-platform access.

Its architecture is designed to support multiple educational institutions while maintaining tenant-aware data access, granular permissions, and configurable institutional settings.

## Key Features

### School Management
- Student and teacher administration
- Academic years, semesters, and class management
- Attendance and examination management
- Grades and academic performance tracking
- Parent and student portals
- Institutional and organizational management

### Multi-Tenant SaaS Architecture
- Multiple independent educational institutions
- Tenant-aware application architecture
- School and campus management
- Tenant-specific configuration
- Role-based access control
- Subscription and billing foundations

### AI & Learning Intelligence
- AI-powered educational assistant
- Personalized learning plans
- Exercise and assessment generation
- Learning performance analysis
- Explainable, rule-based learning indicators
- Teacher-reviewed learning submissions
- Educational knowledge management foundations

### Enterprise Capabilities
- Granular permissions and custom roles
- Security and audit logging
- Multi-factor authentication foundations
- Subscription management
- Stripe payment integration foundations
- Financial analytics and reporting
- Stimulsoft reporting integration

### Cross-Platform Experience
- Responsive web application
- React Native mobile application
- Expo-based mobile development
- Persian and English interfaces
- RTL and LTR layout support
- Jalali and Gregorian date presentation

---

## Technology Stack

| Layer | Technologies |
|---|---|
| Backend | ASP.NET Core Web API, C# |
| Frontend | React, JavaScript, CSS |
| Mobile | React Native, Expo |
| Database | Microsoft SQL Server |
| ORM | Entity Framework Core |
| Authentication | JWT, MFA, ASP.NET Core security |
| Authorization | Role-Based Access Control (RBAC) |
| Payments | Stripe integration |
| Reporting | Stimulsoft Reports |
| AI | AI provider integration and learning intelligence |
| DevOps | Docker, Docker Compose, GitHub Actions |
| API Documentation | Swagger / OpenAPI |

*The exact versions and package dependencies are defined in the project files.*

## Architecture

Danesh School follows a modular, API-driven architecture.

```text
Danesh School
│
├── Backend
│   ├── ASP.NET Core Web API
│   ├── Application Services
│   ├── Domain
│   ├── Infrastructure
│   ├── Authentication & Authorization
│   ├── Multi-Tenant Services
│   ├── AI & Learning Intelligence
│   └── Reporting
│
├── Frontend
│   ├── React Application
│   ├── Role-Based Portals
│   ├── Administration
│   ├── Academic Management
│   └── SaaS Management
│
├── Mobile
│   ├── React Native
│   ├── Expo
│   ├── Student Experience
│   ├── Parent Experience
│   └── Teacher Experience
│
├── Database
│   ├── SQL Server
│   ├── Entity Framework Core
│   └── Database Migrations
│
├── Infrastructure
│   ├── Docker
│   ├── CI/CD
│   └── Deployment Configuration
│
└── Documentation
    ├── Architecture
    ├── API Testing
    └── Release Documentation
```

## Security & Data Protection

Security is a core architectural consideration.

Key security capabilities include:

- JWT-based authentication
- Multi-factor authentication foundations
- Role and permission-based authorization
- Tenant-aware data access
- Audit trail infrastructure
- API rate limiting
- Secure configuration through environment variables
- Protection of sensitive configuration and credentials

**Privacy principle:** Educational analytics should support human decision-making rather than automatically determine student grades, admissions, or disciplinary outcomes.

## Internationalization

Danesh School is designed for international educational environments.

- Persian and English language support
- Right-to-left and left-to-right interfaces
- Jalali dates for Persian interfaces
- Gregorian dates for English interfaces
- Configurable institutional settings
- Multi-currency billing foundations

## Project Development Roadmap

The project is developed incrementally through structured development phases.

| Phase | Focus |
|---|---|
| 01–03 | Core platform, academic modules, authentication and reporting |
| 04–12 | School management capabilities and platform expansion |
| 13 | React Native mobile application |
| 14 | Production security and DevOps foundations |
| 15 | Multi-tenant SaaS architecture |
| 16 | Advanced RBAC and permissions |
| 17 | Subscription and billing foundations |
| 18 | Stripe payment integration |
| 19 | Enterprise billing and revenue analytics |
| 20 | Learning intelligence and educational analytics |
| 21 | AI tutor and personalized learning |
| 22 | Knowledge base, RAG and intelligent content management — planned |

The roadmap describes development scope, not a claim that every feature has passed production acceptance testing.

## Getting Started

### Prerequisites

- .NET SDK compatible with the backend target framework
- Node.js and npm
- Microsoft SQL Server
- Visual Studio or Visual Studio Code
- Expo development tools for mobile development
- Docker (optional)

### Backend

```bash
cd backend
dotnet restore
dotnet build
```

Configure the SQL Server connection string and required secrets through environment variables or the .NET Secret Manager.

Run the API:

```bash
dotnet run
```

### Frontend

```bash
cd frontend
npm install
npm run dev
```

### Mobile Application

```bash
cd mobile
npm install
npx expo start
```

*Adjust directory names and startup commands according to the final repository structure.*

## Configuration & Environment Variables

Never commit production credentials, API keys, database passwords, or payment secrets.

Typical configuration includes:

```env
ConnectionStrings__SchoolDb=YOUR_DATABASE_CONNECTION
JWT_SECRET=YOUR_SECURE_JWT_SECRET
DANESH_AI_API_KEY=YOUR_AI_PROVIDER_KEY
STRIPE_SECRET_KEY=YOUR_STRIPE_SECRET
STRIPE_WEBHOOK_SECRET=YOUR_WEBHOOK_SECRET
```

Use dedicated development and production configurations.

## Quality & Testing

The project includes API smoke-test collections, development documentation, and CI/CD foundations.

Before production deployment, verify:

- Backend build and automated tests
- Frontend production build
- Database migrations
- Tenant isolation
- Authorization and access-control policies
- Payment webhook verification
- Mobile application builds
- Backup and recovery procedures

Production readiness should only be claimed after these checks have passed in the target environment.

## Reporting

The platform uses **Stimulsoft Reports** as its reporting engine for institutional and administrative reporting.

Planned and integrated reporting areas include:

- Student performance
- Attendance
- Academic results
- Enrollment
- Subscription invoices
- Financial analytics

## Project Goals

Danesh School aims to demonstrate practical engineering capabilities across:

- Enterprise application development
- Modular backend architecture
- SaaS and multi-tenant system design
- Cross-platform application development
- Authentication and authorization
- AI-assisted educational workflows
- Financial and subscription management
- Internationalization and accessibility
- Deployment and DevOps practices

## License

Choose and add an appropriate license before distributing or accepting external contributions.

## Author

**Danesh School** is an independently developed EdTech software project.

For technical discussions, collaboration, or professional opportunities, feel free to connect through GitHub.

---

<p align="center">
  <strong>Danesh School — Building Smarter Educational Experiences.</strong>
</p>
