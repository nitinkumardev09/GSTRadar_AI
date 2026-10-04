# GSTRadar AI
> **"Pocket AI Auditor — Catch ITC Leaks Before Monthly Filing."**  
> *Zero-Egress, Open-Source Automated GST Reconciliation, Edge OCR & Vendor Recovery Platform.*  
> *Universal Single-Codebase Architecture for Web (PWA), Android (.aab/.apk), and iOS (.ipa) powered by MulanJS & MulanUI.*

---

## 1. Executive Summary & Brand Identity

- **App Name:** GSTRadar AI
- **Tagline:** Pocket AI Auditor — Catch ITC Leaks Before Monthly Filing.
- **Target Audience:** Chartered Accountants (CAs), Tax Advocates, Accounting Firms, and Tier-2/3 MSME CFOs.
- **Core Value Proposition:** 
  Cross-platform tool enabling CAs and junior audit articles to scan paper receipts via camera, parse them in under 400ms using local neural OCR (PaddleOCR), reconcile instantly against official government GSTR-2B data, flag Section 16(2)(aa) discrepancies, and dispatch 1-tap bilingual WhatsApp deficiency notices to defaulting vendors.
- **Universal Multi-Platform Support:**
  Single universal codebase built with **MulanJS** (`@mulanjs/mulanjs`) and **MulanUI** (`@mulanui/mulanui`), compiled to:
  - **Web (PWA / SPA):** Desktop browser experience for CA office partners.
  - **Android (.aab / .apk):** Native camera and filesystem integration for article assistants on Android smartphones.
  - **iOS (.ipa):** Native container via Capacitor for iPad and iPhone audits.
- **Brand Identity Concept:** **Option 1 (The Radar Shield)**
  - Hexagon security shield contour (Bank-grade privacy & DPDP Act 2023 compliance).
  - Concentric radar arcs in Saffron (`#f59e0b`) and India Green (`#10b981`) on Deep Navy (`#0f172a`) and Crisp White surfaces.

---

## 2. High-Level Technical Architecture

```text
┌────────────────────────────────────────────────────────────────────────┐
│                   Universal MulanJS Client (ui/)                       │
│   • MulanJS SFCs (.mujs)  • Mulan Chronos Router  • MulanUI Components │
├─────────────────────────┬──────────────────────┬───────────────────────┤
│        Web (PWA)        │    Android (.aab)    │       iOS (.ipa)      │
│   Chrome / Edge / PWA   │  Capacitor / Android │    Capacitor / Xcode  │
└─────────────────────────┴──────────┬───────────┴───────────────────────┘
                                     │ HTTPS / REST (JWT Auth)
                                     ▼
┌────────────────────────────────────────────────────────────────────────┐
│                       ASP.NET Core 9 Web API (api/)                    │
│     Clean Architecture: Invoices, Clients, Reconciliation Engine       │
└──────────────┬─────────────────────┬───────────────────┬───────────────┘
               │ Subprocess / gRPC   │ EF Core / Npgsql  │ HTML / CSV
               ▼                     ▼                   ▼
┌────────────────────────┐ ┌───────────────────┐ ┌───────────────────────┐
│ Local AI OCR (ai/)     │ │ PostgreSQL (db/)  │ │ Reports Engine        │
│ • PaddleOCR Extraction │ │ • Schema DDL      │ │ (report/)             │
│ • OpenCV Preprocessing │ │ • Seed Data       │ │ • Sec 16(2)(aa) Audit │
│ • Zero Cloud Egress    │ │ • Docker-Compose  │ │ • Workpaper CSV Expor │
└────────────────────────┘ └───────────────────┘ └───────────────────────┘
```

---

## 3. Five-Tier Directory Structure

The project is cleanly segregated into 5 purpose-built modules:

```text
GSTRadar_AI/
├── README.md                           # Master Architecture & Implementation Guide
├── buisneemodel.md                     # Commercial Strategy & Financial Projections
├── .gitignore                          # Excludes node_modules, build outputs, bin, obj
│
├── ui/                                 # 1. Universal MulanJS Frontend (Web, Android, iOS)
│   ├── package.json                    # @mulanjs/mulanjs + @mulanui/mulanui
│   ├── capacitor.config.json           # Native Android/iOS packaging config
│   ├── mulan.config.js                 # Mulan framework configuration
│   ├── tsconfig.json                   # TypeScript configuration
│   ├── webpack.config.js               # Webpack bundler configuration
│   ├── public/
│   │   ├── index.html                  # HTML5 Mount Point
│   │   ├── manifest.json               # Progressive Web App manifest
│   │   └── icon-shield.svg             # Radar Shield Vector Brand Asset
│   └── src/
│       ├── main.ts                     # MulanJS Router, MulanUI init, App Bootstrap
│       ├── mulan-env.d.ts              # MulanJS & MulanUI type declarations
│       ├── style.css                   # Global styles & theme variables
│       ├── components/
│       │   └── Header.mujs             # Radar Shield Brand Header & Navigation
│       ├── pages/
│       │   ├── Home.mujs               # Live Reconciliation Dashboard & Camera Desk
│       │   └── About.mujs              # DPDP Act Privacy & Architecture Specs
│       └── services/
│           ├── apiService.ts           # ASP.NET Core 9 API & WhatsApp URL generator
│           └── cameraService.ts        # Universal Native & Web Camera capture
│
├── api/                                # 2. ASP.NET Core 9 Web API (Backend)
│   ├── Controllers/
│   │   ├── InvoicesController.cs       # Scan ingestion & reconciliation endpoint
│   │   ├── ClientsController.cs        # CA Client Portfolio management
│   │   └── ReconController.cs          # Bulk GSTR-2B JSON reconciliation
│   ├── Domain/
│   │   ├── Entities/                   # Client, Invoice, Discrepancy
│   │   └── Enums/                      # ReconStatus, NoticeStatus
│   ├── Services/
│   │   ├── ReconEngine.cs              # Statutory Section 16(2)(aa) matching logic
│   │   └── WhatsAppService.cs          # Bilingual deficiency notice generator
│   ├── Program.cs                      # Service registration, CORS & middleware
│   ├── appsettings.json
│   └── api.csproj
│
├── db/                                 # 3. Database Layer (PostgreSQL 16)
│   ├── init.sql                        # PostgreSQL DDL with strict enums & audit rules
│   ├── seed.sql                        # Sample CA clients, invoices & discrepancies
│   └── docker-compose.yml              # Local containerized PostgreSQL 16
│
├── ai/                                 # 4. Local Open-Source Extraction (Zero Egress)
│   ├── worker.py                       # FastAPI + PaddleOCR worker
│   ├── requirements.txt                # paddleocr, paddlepaddle, opencv-python
│   └── Dockerfile                      # Container for air-gapped deployment
│
└── report/                             # 5. Statutory Reporting & Export Engine
    ├── templates/
    │   └── discrepancy_audit_report.html # CA Section 16(2)(aa) audit sheet template
    └── export_service.js               # CSV/JSON workpaper exporter for CAs
```

---

## 4. Frontend Layer: Universal MulanJS & MulanUI (`ui/`)

The client application runs from a single codebase across Web, Android, and iOS:

### 4.1 Running the Frontend Locally

```bash
cd ui
npm install
npm i @mulanui/mulanui@0.2.0-dev.3
npm run dev
```

### 4.2 Building the Production Bundle

```bash
npm run build
```

### 4.3 Native Android & iOS Deployment (Capacitor)

```bash
# 1. Install Capacitor Native Core & Camera Plugins
npm install @capacitor/core @capacitor/cli @capacitor/camera @capacitor/filesystem

# 2. Add Android and iOS Platforms
npm install @capacitor/android @capacitor/ios
npx cap add android
npx cap add ios

# 3. Synchronize Web Build to Native Containers
npm run build
npx cap sync

# 4. Launch Native Build IDEs
npx cap open android   # Generates Android Studio project (.apk / .aab)
npx cap open ios       # Generates Xcode project (.ipa)
```

---

## 5. Backend Layer: ASP.NET Core 9 Web API (`api/`)

The backend coordinates the reconciliation engine, client portfolios, and audit trails.

### 5.1 Building and Running the API

```bash
cd api
dotnet restore
dotnet build
dotnet run
```

Endpoints exposed:
- `GET /health` — API health check and statutory standard confirmation.
- `POST /api/invoices/reconcile-scan` — Instant reconciliation of camera/OCR invoice against GSTR-2B.
- `GET /api/invoices/sample-discrepancies` — List active client discrepancies.
- `GET /api/clients` — CA portfolio clients list.
- `POST /api/recon/batch-reconcile` — Batch reconciliation of GSTR-2B JSON arrays.

---

## 6. Database Layer: PostgreSQL 16 (`db/`)

The database enforces Section 16(2)(aa) constraints and immutable audit logs for DPDP Act 2023 compliance.

### 6.1 Launching with Docker Compose

```bash
cd db
docker compose up -d
```

This starts PostgreSQL on port `5432` and automatically executes `init.sql` followed by `seed.sql`.

---

## 7. Local AI OCR Microservice (`ai/`)

Runs completely locally on the user's workstation or on-premises server. **No invoice data ever leaves the local network.**

### 7.1 Running the OCR Worker

```bash
cd ai
pip install -r requirements.txt
python worker.py
```

Endpoints exposed:
- `GET /health` — Verifies engine status and confirms Zero-Cloud Egress.
- `POST /process-ocr` — Accepts invoice image and returns structured GSTIN, invoice number, and tax breakdown.

---

## 8. Reporting & CA Workpapers Engine (`report/`)

Provides statutory reports and workpaper generation:
- `report/templates/discrepancy_audit_report.html` — Printable audit sheet with CA and article assistant verification blocks.
- `report/export_service.js` — Function `generateDiscrepancyCsv(invoices)` generating standard GST audit CSV workpapers.

---

## 9. Implementation Checklist & Timeline

| Day | Module / Focus Area | Key Deliverable |
| :--- | :--- | :--- |
| **Day 1** | **`db/` & `api/` Core** | Run `init.sql`, establish ASP.NET Core 9 Web API, and unit test `ReconEngine.cs` against Section 16(2)(aa) tolerance limits. |
| **Day 2** | **`ai/` Microservice** | Deploy containerized FastAPI + PaddleOCR worker returning bounding boxes, GSTINs, and numerical tax fields in <400ms. |
| **Day 3** | **`ui/` MulanJS Setup** | Build universal MulanJS frontend with Option 1 Radar Shield, MulanUI components, and responsive layout. |
| **Day 4** | **Reconciliation Flow** | Connect `ui/` to `api/`, bind live camera scanner (`cameraService.ts`), and wire WhatsApp deficiency notice dispatcher. |
| **Day 5** | **`ui/` Mobile Containers** | Sync assets to Android and iOS via `npx cap sync`, test offline camera scanning and flight-mode local cache on real device. |
| **Day 6** | **`report/` & CA Pilot** | Render statutory audit reports, onboard 3 pilot CA study circle firms, test 50 physical bills against live GSTR-2B JSON dumps. |
