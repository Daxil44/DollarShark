# 🦈 DollarShark roadmap

One path from today to v1 (friends can use it) and beyond. Work top to bottom; move on when a stage's **Done when** is true. Tick boxes as items land.

Hosting choice: **AWS Lightsail + Docker Compose + PostgreSQL container + Caddy (automatic HTTPS)**, S3 for files and backups, GitHub Actions for CI/CD. Keep costs low: set an AWS budget alert before creating anything.

---

## ✅ Stage 0 — Already done

- [x] Phase 1 — Project foundation, database, API, frontend
- [x] Phase 2 — Accounts, categories, transactions, filters
- [x] Phase 2.5 — Authentication and multi-user support
- [x] 3.1 — Document upload infrastructure
- [x] 3.2 — CSV statement imports
- [x] 3.3 — Import preview and validation
- [x] 3.4 — Duplicate detection
- [x] 3.4.2 — Scotiabank and Amex CSV compatibility
- [x] Dashboards: opening balances, linked transfers, account dashboards, balance history, consolidated dashboard, financial insights
- [x] UI polish: landing page, sign-in/sign-up redesign, tabbed dashboard
- [x] Email confirmation and password reset (SMTP / Gmail, dev log mode)
- [x] Continue with Google (code ready; Google Cloud keys added at deployment)
- [x] Rate limiting on sign-in and email endpoints

---

## 🚀 Road to v1

### Stage 1 — Launch hardening (code)

**Security and reliability**
- [x] Production HTTPS and hosting setup: HTTPS redirect + HSTS, persisted login-cookie (data-protection) keys, forwarded headers for running behind Nginx/a load balancer, exact `FrontendOrigin`
- [x] Global error handling: `UseExceptionHandler` + ProblemDetails on the API (no stack traces); React error boundary so one failing chart doesn't blank the page
- [x] Rate limit on statement upload
- [x] Delete my account: remove the user's data and stored statement files (PIPEDA)

**Product**
- [x] Auto-categorization rules (e.g. "description contains FRESHMART → Groceries"), applied on import
- [x] First-run guide: add account → upload statement → review

**Quality**
- [x] CI pipeline: GitHub Action running `dotnet test`, frontend build and lint on every PR
- [x] Update the docs: README "out of scope" list, `architecture.md` (multi-user + auth), short deployment guide

Suggested PRs: (1) production setup + error handling + upload limit → (2) CI → (3) delete account → (4) auto-categorization + first-run guide → (5) docs.

**Done when:** all tests pass, CI is green, and the PRs are merged.

### Stage 2 — Deployment readiness audit *(hosting Phase 0)*

- [ ] Inspect repository, database, authentication, configuration and deployment requirements — written report, no code changes

**Done when:** there is a checklist of everything Docker and AWS will need.

### Stage 3 — Dockerize DollarShark *(hosting Phase 1)*

- [x] Production Dockerfile for the ASP.NET Core API
- [x] Web image serving the built React app and proxying `/api` to the API (same origin) — Caddy instead of Nginx: automatic HTTPS
- [x] PostgreSQL container (moved from SQL Server Express, which needs ≥ 2 GB RAM)
- [x] Docker Compose with persistent volumes: database, statement files, data-protection keys
- [x] Database migration step as part of deployment (API migrates on startup when `Database:MigrateOnStartup=true`)
- [x] Test the complete application locally (http + HTTPS through Caddy)

**Done when:** `docker compose up` runs the whole app locally.

### Stage 4 — Production configuration and security *(hosting Phase 2)*

- [x] Separate development and production settings
- [x] Environment variables and secrets (DB password, SMTP, Google keys, backup keys) — only in the server's `.env`, never in git
- [x] Frontend production build uses same-origin API URLs
- [x] Verify secure cookies, CSRF and CORS in production mode (live site over HTTPS)
- [x] Database not publicly exposed (no published port)
- [x] Verify authentication and multi-user isolation (Stage 9 two-account check)

**Done when:** the Docker stack runs in Production mode and two accounts cannot see each other's data.

### Stage 5 — AWS fundamentals and Lightsail *(hosting Phase 3)*

- [x] Create AWS account (Free plan: $100 credits, ends ~late May 2027)
- [x] Billing budget alert: "DollarShark monthly", $10/month (normal usage ≈ $5–6), emails at 85%, 100% and forecast
- [x] Understand IAM: least-privilege IAM user `dollarshark-backup` for S3 backups
- [x] Create a Lightsail Ubuntu instance ($5 / 512 MB + 2 GB swap in Ohio: the AWS Free plan blocks bigger sizes)
- [x] Static IP, SSH key access, firewall (only 22, 80, 443)
- [ ] Basic Linux server administration
- [x] Install Docker and Docker Compose
- [x] MFA on the AWS sign-in profile (this account signs in through an AWS profile; AWS manages the root user)

**Done when:** you can SSH in and run `docker --version`.

### Stage 6 — Deploy DollarShark *(hosting Phase 4)*

- [x] Deploy the containers — live at https://dollarshark.ca
- [x] ~~Configure Nginx~~ Caddy does this (reverse proxy + automatic HTTPS)
- [x] Domain name and HTTPS: `dollarshark.ca` (GoDaddy, renews Nov 2027), Let's Encrypt via Caddy
- [x] Email provider: Gmail App Password
- [x] Turn on Continue with Google with the production redirect URI (`https://dollarshark.ca/signin-google`; Google Cloud project `dollarshark`, consent screen in production, privacy page at `/privacy`) — 2026-11-28
- [x] Test registration, email confirmation, login and transactions

**Done when:** friends can open `https://<your-domain>`, sign up, confirm and add transactions.

### Stage 7 — AWS S3 and backups *(hosting Phase 5)*

- [x] Encrypted, scheduled backups: `backup` container, nightly `pg_dump` + statement files, AES-256 (gpg), newest 7 on the server, `restore.sh list / test / restore`
- [x] Private S3 bucket `dollarshark-backups` (versioning, 30-day lifecycle) + IAM user `dollarshark-backup` that can add/read but not delete backups: AWS console steps in `docs/deployment.md` § 7
- [x] Lightsail automatic snapshots on (daily, last 7 kept)
- [x] Restore test on the live server (`docker compose exec backup restore.sh test`) — passed 2026-11-22
- [ ] *Later (optional):* store statement uploads in S3 directly (new `IStatementStorage`); not needed for safety, since the nightly backup already includes the files

**Done when:** a test database has been deleted and restored from backup.

### Stage 8 — Continuous deployment *(hosting Phase 6)*

- [x] Build Docker images automatically (`.github/workflows/deploy.yml`, runs after CI passes on `main`)
- [x] Push images to a registry (ghcr.io, tagged with the commit id + `latest`)
- [x] Deploy changes to Lightsail (SSH key that may only run `git pull && sh deploy.sh`)
- [x] Deployment health checks (`/health`) with automatic rollback (`deploy.sh`)
- [x] Rollback procedure: `sh deploy.sh <commit-id>` (docs/deployment.md § 8d)
- [x] One-time setup: deploy key + 3 GitHub secrets, first automatic deploy, images made public
- [x] Practise a rollback on the live server (2026-11-28)

**Done when:** merging to `main` deploys automatically and a rollback has been practised.

### Stage 9 — Production verification and launch 🎉 *(hosting Phase 7)*

- [x] Test two or more separate user accounts (each sees only its own data)
- [x] Test file upload and access permissions
- [x] Test data persistence after container restart (still signed in, data intact)
- [x] Delete-account check on the live site
- [x] Test backup recovery (`restore.sh test` passed on the live server, Stage 7)
- [x] Outside security check: https redirect, valid certificate, only ports 22/80/443 open, API returns 401 without login
- [x] HSTS + Permissions-Policy headers on every page (Caddy)
- [x] Email check: sign-up confirmation and password-reset emails arrive (real Gmail)
- [x] Review resource usage: 512 MB RAM (~126 MB free + 2 GB swap), disk 51% — API switched to the lighter workstation GC
- [x] MFA on the AWS sign-in profile (+ recovery email)

🎉 **v1 launched (2026-11-28)** — invite friends. Reminder: AWS Free plan ends ~late May 2027 → upgrade the plan in early May.

**Done when:** everything passes — invite friends.

---

## 📈 After v1

### Stage 10 — Quick wins
- [ ] Export to CSV
- [x] Smaller page download: every page loads on demand, charts only on the Dashboard, React/Bootstrap/charts in separate long-cached files (first visit ≈ 106 KB of JavaScript instead of 293 KB, compressed); Caddy caches fingerprinted files for a year
- [ ] Production logging without SQL text or personal data
- [ ] Cloudflare Web Analytics: privacy-friendly visitor stats (page views, countries, devices) — free, no cookies, so no consent banner; add the beacon script to `frontend/index.html` with the site token

### Stage 11 — Smarter imports
- [x] Institution picker on Add account: 19 Canadian banks/cards with coloured initials badges + "Other" for anything else (badge also shown in the accounts list)
- [x] More statement formats: TD, CIBC (no header row), RBC (CAD$/USD$), BMO bank (info lines + DEBIT/CREDIT) and BMO Mastercard — auto-detected; the import preview shows the detected format and warns if the file's bank doesn't match the account's bank
- [ ] Test with real exports from friends (layouts were built from the banks' published export shapes)
- [ ] "Map my columns" screen for unknown CSVs
- [ ] XLSX statement parsing

### Stage 12 — Receipts *(3.5)*
- [ ] Upload, view and organize receipts (stored in S3)

### Stage 13 — PDF statements *(3.6 + 3.7)*
- [ ] Extract transactions from text-based PDFs
- [ ] Support different banks and credit cards

### Stage 14 — Receipt intelligence *(3.8 + 3.9)*
- [ ] Extract merchant, date, taxes and total
- [ ] Match receipts to bank transactions

### Stage 15 — OCR for scanned documents *(3.10)*
- [ ] Handle scanned statements and receipts (e.g. Amazon Textract — billed per page, set a usage cap)

### Stage 16 — Money insights
- [ ] Monthly budgets per category with progress bars
- [ ] Recurring charge and subscription detection
- [ ] Edit many transactions at once

### Stage 17 — Telegram integration *(original Phase 5)*
- [ ] Telegram bot for balances and quick expense entry (good place to learn AWS Lambda)

### Stage 18 — Polish and extra security
- [ ] Dark mode
- [ ] Two-factor login (authenticator apps) — move earlier if many users join
