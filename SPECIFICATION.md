# Shasec - Project Specification

## 1. Project Overview

**Project Name:** Shasec

**Description:** A temporary secret and file sharing platform that allows users to securely share sensitive information with configurable lifetime and access restrictions.

**Version:** 1.0

---

## 2. Core Features

### 2.1 Anonymous Secret Sharing
- Users can share secrets/sensitive information without requiring authentication
- No account creation or login needed for text sharing.
- Login required for file sharing.
- Secrets remain anonymous unless explicitly identified by the user

### 2.2 Selectable Lifetime
- Configurable expiration time for shared secrets
- Options for lifetime duration:
  - Short-term (minutes)
  - Medium-term (hours)
  - Long-term (days)
  - Custom duration
- Automatic deletion of secrets after expiration

### 2.3 Random Link Generation
- Cryptographically secure random link generation
- Unique URLs for each shared secret
- Non-sequential, unpredictable link formats
- Difficult to guess or brute-force

### 2.4 Source IP Limitation on Read
- Restrict secret access to specific IP addresses
- Single IP or multiple IP whitelisting
- Optional feature - can be disabled for unrestricted sharing
- Prevents unauthorized access from different locations

### 2.5 Optional Password Protection
- Optional password for reading saved secret or file
- Passwords are hashed (not stored in plain text)
- Optional: disabled by default unless user enables it

### 2.6 Multi-Language Support
- Sender can select language for recipient viewing the shared link
- English is the default language
- Language selection applies to the entire UI experience

---

## 2.7 Authentication & Authorization

### Local Accounts
- SQL database-backed local user accounts
- Created and managed by administrators
- Full administrative control

### OIDC Integration
- Support for OpenID Connect (OIDC) providers
- Azure Entra (formerly Azure AD) integration
- Any trusted OIDC provider can be configured
- Persistent accounts linked to OIDC identities
- Single sign-on (SSO) capability

### Account Types
- **Admin Accounts**: Manage users, audit logs, system configuration
- **User Accounts**: Upload files, manage their own secrets
- **Anonymous Access**: Text sharing without login

---

## 3. Functional Requirements

### 3.1 Secret Creation
- [ ] Anonymous users can paste/input secret text without login
- [ ] Authenticated users can upload files
- [ ] System generates random unique URL/link
- [ ] User can set expiration time
- [ ] User can optionally specify allowed source IP(s)
- [ ] User can optionally set password protection (optional, hashed)
- [ ] Sender selects language for recipient viewing (English default)
- [ ] Confirmation page with shareable link
- [ ] Option to copy link to clipboard

### 3.2 Secret Retrieval
- [ ] Secrets accessible via unique URL
- [ ] IP validation before displaying secret
- [ ] Display warning if access attempted from unauthorized IP
- [ ] Password validation if password-protected (hashed comparison)
- [ ] One-time read option (auto-delete after first access)
- [ ] Multiple read option (available until expiration)
- [ ] Display remaining time/expiration countdown
- [ ] Warning if unusually many read requests (if link has been compromised)
- [ ] Recipient sees UI in sender-selected language

### 3.3 Storage & Management
- [ ] Secure storage of secrets (encrypted)
- [ ] Automatic cleanup of expired secrets
- [ ] No persistent user data collection
- [ ] Minimal logging (security audit only)

---

## 4. Non-Functional Requirements

### 4.1 Security
- [ ] Secrets encrypted at rest
- [ ] HTTPS/TLS for all communication
- [ ] No sensitive data in URL parameters
- [ ] CSRF protection
- [ ] Rate limiting to prevent abuse
- [ ] No tracking or analytics on secrets

### 4.2 Performance
- [ ] Fast link generation
- [ ] Quick secret retrieval
- [ ] Minimal server memory footprint
- [ ] Efficient database queries

### 4.3 Availability & Reliability
- [ ] Database-backed session management for state persistence
- [ ] Supports multiple parallel frontend instances
- [ ] Load balancing compatible (stateless backend design)
- [ ] Graceful error handling
- [ ] Session failover across instances

### 4.4 Privacy & Compliance
- [ ] No data retention beyond expiration
- [ ] GDPR compliant (minimal data collection)
- [ ] Privacy policy clearly displayed
- [ ] No third-party tracking

---

## 5. User Interface Requirements

### 5.1 Creation Page
- Simple, clean interface
- Text input or file upload
- Lifetime selector (dropdown/slider)
- Optional IP restriction field
- Generate/Create button
- Clear error messages

### 5.2 Retrieval Page
- Display secret safely
- Default blur on text.
- Button to unblur.
- Show expiration time/countdown
- Copy to clipboard button
- Security/IP restriction status indicator
- Show amount of read requests.

### 5.3 General
- Responsive design (mobile-friendly)
- Dark/light mode support (optional)
- Accessibility compliance (WCAG 2.1 AA)

---

## 6. Technical Specifications

### 6.1 Backend
- [ ] Language/Framework: [C#]
- [ ] Database: [SQLLite or MSSQL depending on environment variables]
- [ ] Encryption: AES-256 or equivalent
- [ ] API endpoints for secret creation and retrieval

### 6.2 Frontend
- [ ] Language: .NET using Mudblazor (https://www.mudblazor.com/getting-started/installation#online-playground)
- [ ] Responsive design framework
- [ ] No external dependencies for core functionality

### 6.3 Infrastructure
- [ ] Hosting platform: [Containerized using Docker]
- [ ] Logging & monitoring
- [ ] Automated deployments
- [ ] Database backups

---

## 7. Data Models

### Secret Object
```
{
  id: UUID,
  content: string (encrypted),
  createdBy: integer (optional),
  contentType: enum (text, file),
  createdAt: timestamp,
  expiresAt: timestamp,
  allowedIPs: array of IP addresses (optional),
  oneTimeRead: boolean,
  accessCount: integer,
  isExpired: boolean,
  passwordProtected: boolean,
  passwordHash: string (hashed, nullable),
  language: string (default: 'en'),
  readWarningThreshold: integer (max read requests before warning)
}
```

---

## 8. API Endpoints (Proposed)

### Create Secret
- **POST** `/api/secrets`
- Request body: `{ content, lifetime, allowedIPs, oneTimeRead, password (optional), language }`
- Response: `{ link, expiresAt, secretId }`
- Authentication: Optional (anonymous for text, required for files)

### Retrieve Secret
- **GET** `/api/secrets/{secretId}`
- Query params: `password` (if required)
- Validation: IP check, expiration check, password validation
- Response: `{ content, expiresAt, accessCount, language }`

### Verify Password
- **POST** `/api/secrets/{secretId}/verify-password`
- Request body: `{ password }`
- Response: `{ valid: boolean }`

### Delete Secret
- **DELETE** `/api/secrets/{secretId}`
- Authentication: Creator or Admin
- Response: `{ success }`

### List Secrets (Admin)
- **GET** `/api/admin/secrets`
- Authentication: Admin only
- Response: `{ secrets: [...], total, page }`

### Get Secret Metrics (Admin)
- **GET** `/api/admin/secrets/{secretId}/metrics`
- Authentication: Admin only
- Response: `{ accessCount, uniqueIPs, lastAccessed, warnings }`

### User Authentication
- **POST** `/api/auth/login` - Local account login
- **POST** `/api/auth/oidc/callback` - OIDC provider callback
- **POST** `/api/auth/logout` - Session logout
- **GET** `/api/auth/me` - Current user info

### User Management (Admin)
- **POST** `/api/admin/users` - Create local user
- **GET** `/api/admin/users` - List users
- **PUT** `/api/admin/users/{userId}` - Update user
- **DELETE** `/api/admin/users/{userId}` - Delete user

---

## 9. Success Criteria

- [ ] Secrets can be created and retrieved successfully
- [ ] Expiration works as configured
- [ ] IP restrictions enforce access control
- [ ] Random links are cryptographically secure
- [ ] UI is intuitive and accessible
- [ ] System handles edge cases gracefully
- [ ] Performance meets latency targets
- [ ] Security audit passed

---

## 10. Future Enhancements

- QR code generation for easy sharing
- Password protection for secrets
- Burn-on-read (automatic deletion after first access)
- Multiple recipients with individual tracking
- Integration with messaging platforms
- Admin dashboard for monitoring
- Rate limiting per IP

---

## 11. Dependencies & Tools

| Tool/Library | Purpose | Version | Status |
|---|---|---|---|
| MudBlazor | UI Component Framework | Latest | Active |
| Entity Framework Core | ORM for Data Access | Latest | Active |
| BouncyCastle.Cryptography | Encryption & Hashing | Latest | Active |
| IdentityModel | OIDC/OAuth2 Client | Latest | Active |
| AspNetCore.Identity | User Management | Built-in (.NET) | Active |
| AutoMapper | Object Mapping | Latest | Active |
| Serilog | Structured Logging | Latest | Active |
| Docker | Containerization | Latest | Active |
| SQLite | Default Database (Dev) | Latest | Active |
| SQL Server | Production Database | 2019+ | Active |

---

## 12. Timeline & Milestones

| Phase | Description | Target Date |
|---|---|---|
| Planning | Requirements finalization | [TBD] |
| Development | Core feature implementation | [TBD] |
| Testing | QA and security testing | [TBD] |
| Deployment | Production release | [TBD] |

---

## 13. Risks & Mitigation

| Risk | Probability | Impact | Mitigation |
|---|---|---|---|
| Secret leakage due to weak encryption | Low | Critical | Use industry-standard encryption (AES-256) |
| DoS attacks on link generation | Medium | High | Implement rate limiting and CAPTCHA |
| Database outages | Low | Critical | Automated backups and failover system |
| Privacy violations | Low | Critical | Minimal data collection, clear policies |

---

## 14. Sign-off

**Document Version:** 1.0  
**Created:** 2026-08-11  
**Last Updated:** 2026-08-11  
**Author:** Development Team  
**Status:** Draft

---

*This specification is a living document and subject to change based on stakeholder feedback and project requirements.*
