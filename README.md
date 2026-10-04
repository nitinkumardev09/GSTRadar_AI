# GSTRadar AI
> **"Pocket AI Auditor — Catch ITC Leaks Before Monthly Filing."**  
> *Zero-Egress, Open-Source Automated GST Reconciliation, Edge OCR & Vendor Recovery Platform.*

---

## 1. Executive Summary & Brand Identity

- **App Name:** GSTRadar AI
- **Tagline:** Pocket AI Auditor — Catch ITC Leaks Before Monthly Filing.
- **Target Audience:** Chartered Accountants (CAs), Tax Advocates, Accounting Firms, and Tier-2/3 MSME CFOs.
- **Core Value Proposition:** 
  Mobile-first tool enabling CAs and junior audit articles to scan paper/printed receipts via camera, parse them in under 400ms using local neural OCR (PaddleOCR), reconcile instantly against official government GSTR-2B data, flag Section 16(2)(aa) discrepancies, and dispatch 1-tap bilingual WhatsApp deficiency notices to defaulting vendors.
- **Brand Identity Concept:** **Option 1 (The Radar Shield)**
  - Hexagon security shield contour (Bank-grade privacy & DPDP Act compliance).
  - Concentric radar arcs in Saffron (`#f59e0b`) and India Green (`#10b981`) on Deep Navy (`#0f172a`) and Crisp White surfaces.

---

## 2. High-Level Technical Architecture
┌──────────────────────────────────────────────┐
                  │    mulanjs Universal Frontend (Single Code) │
                  │       Web (PWA) | Android (.aab) | iOS (.ipa)│
                  └──────────────────────┬───────────────────────┘
                                         │ HTTPS / REST (JWT Auth)
                                         ▼
                  ┌──────────────────────────────────────────────┐
                  │          ASP.NET Core 9 Web API              │
                  │  Clean Architecture: Auth, Rules, Discrepancy│
                  └──────────────┬──────────────────┬────────────┘
                                 │                  │
            Internal Subprocess / gRPC              │ EF Core / Npgsql
                                 ▼                  ▼
  ┌───────────────────────────────────┐   ┌──────────────────────────────┐
  │  Local OCR & Parsing Microservice │   │    PostgreSQL Database       │
  │  • PaddleOCR (Text extraction)    │   │  • Invoices & Line Items     │
  │  • Qwen-2.5-Coder-7B (Structured) │   │  • GSTR-2B Dumps & Vendors   │
  │  • OpenCV (Deskew & crop)         │   │  • Immutable Audit Logs      │
  └───────────────────────────────────┘   └──────────────────────────────┘
  ---

## 2. Directory Structure

```text
gstradar/
├── client/                     # mulanjs Universal Frontend
│   ├── public/
│   │   ├── manifest.json       # PWA Manifest
│   │   └── icon-shield.svg     # Option 1 Vector Logo
│   ├── src/
│   │   ├── components/         # Dashboard, ScannerModal, ClientSwitcher
│   │   ├── services/           # apiService.js, cameraService.js, storage.js
│   │   └── index.html          # Main Application Entrypoint
│   ├── capacitor.config.json   # Native packaging configuration
│   └── package.json
│
├── server/                     # ASP.NET Core 9 Web API
│   ├── Controllers/            # InvoicesController, ClientsController, ReconController
│   ├── Domain/                 # Entities, Enums (Invoice, Client, Discrepancy)
│   ├── Services/               # ReconEngine.cs, OcrWorkerClient.cs
│   ├── Data/                   # AppDbContext.cs, Migrations/
│   ├── appsettings.json
│   └── GSTRadar.Api.csproj
│
├── ocr-engine/                 # Local Open-Source Extraction (Zero Egress)
│   ├── worker.py               # FastAPI + PaddleOCR worker
│   ├── requirements.txt
│   └── Dockerfile
│
└── database/
    └── init.sql                # Complete PostgreSQL DDL Script

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Strict Enum Domains
CREATE TYPE recon_status_enum AS ENUM ('MATCHED', 'NOT_IN_2B', 'RATE_MISMATCH', 'VALUE_VARIANCE');
CREATE TYPE notice_status_enum AS ENUM ('PENDING', 'SENT', 'RESOLVED');

-- 1. Client Portfolio (Businesses under CA audit)
CREATE TABLE clients (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    trade_name VARCHAR(255) NOT NULL,
    legal_name VARCHAR(255) NOT NULL,
    gstin CHAR(15) NOT NULL UNIQUE,
    pan CHAR(10) GENERATED ALWAYS AS (SUBSTRING(gstin FROM 3 FOR 10)) STORED,
    contact_phone VARCHAR(15),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT chk_gstin CHECK (gstin ~ '^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$')
);

-- 2. Scanned Invoices
CREATE TABLE invoices (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    client_id UUID NOT NULL REFERENCES clients(id) ON DELETE CASCADE,
    vendor_gstin CHAR(15) NOT NULL,
    vendor_name VARCHAR(255) NOT NULL,
    vendor_phone VARCHAR(15),
    invoice_number VARCHAR(50) NOT NULL,
    invoice_date DATE NOT NULL,
    taxable_value NUMERIC(12,2) NOT NULL DEFAULT 0.00,
    cgst_amount NUMERIC(12,2) NOT NULL DEFAULT 0.00,
    sgst_amount NUMERIC(12,2) NOT NULL DEFAULT 0.00,
    igst_amount NUMERIC(12,2) NOT NULL DEFAULT 0.00,
    total_amount NUMERIC(12,2) NOT NULL DEFAULT 0.00,
    recon_status recon_status_enum DEFAULT 'NOT_IN_2B',
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_inv_entry UNIQUE (client_id, vendor_gstin, invoice_number, invoice_date)
);

-- 3. Discrepancies (Tax & ITC Variance Tracker)
CREATE TABLE discrepancies (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    invoice_id UUID NOT NULL REFERENCES invoices(id) ON DELETE CASCADE,
    client_id UUID NOT NULL REFERENCES clients(id) ON DELETE CASCADE,
    mismatch_type recon_status_enum NOT NULL,
    blocked_itc NUMERIC(12,2) NOT NULL,
    notes TEXT,
    notice_status notice_status_enum DEFAULT 'PENDING',
    detected_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- 4. Immutable Audit Trail (Security Rule)
CREATE TABLE audit_logs (
    id BIGSERIAL PRIMARY KEY,
    client_id UUID REFERENCES clients(id),
    action VARCHAR(50) NOT NULL,
    details TEXT NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

CREATE RULE no_update_audit AS ON UPDATE TO audit_logs DO INSTEAD NOTHING;
CREATE RULE no_delete_audit AS ON DELETE TO audit_logs DO INSTEAD NOTHING;

-- Production Query Indexes
CREATE INDEX idx_invoices_recon ON invoices (client_id, recon_status);
CREATE INDEX idx_discrepancies_pending ON discrepancies (client_id, notice_status) WHERE notice_status != 'RESOLVED';
4. Backend Layer: ASP.NET Core 9 (server/)
4.1 Reconciliation Engine (server/Services/ReconEngine.cs)
C#

namespace GSTRadar.Api.Services;

public class ReconResult
{
    public string Status { get; set; } = "NOT_IN_2B";
    public decimal BlockedItc { get; set; }
    public string Notes { get; set; } = string.Empty;
}

public interface IReconEngine
{
    ReconResult Evaluate(decimal bookTaxable, decimal bookTax, decimal? portalTaxable, decimal? portalTax, decimal tolerance = 1.00m);
}

public class ReconEngine : IReconEngine
{
    public ReconResult Evaluate(decimal bookTaxable, decimal bookTax, decimal? portalTaxable, decimal? portalTax, decimal tolerance = 1.00m)
    {
        // Case 1: Vendor return missing in 2B
        if (!portalTaxable.HasValue || !portalTax.HasValue)
        {
            return new ReconResult
            {
                Status = "NOT_IN_2B",
                BlockedItc = bookTax,
                Notes = "Invoice missing in GSTR-2B. Vendor failed to file GSTR-1. Complete ITC blocked."
            };
        }

        decimal taxDiff = Math.Abs(bookTax - portalTax.Value);
        decimal taxableDiff = Math.Abs(bookTaxable - portalTaxable.Value);

        // Case 2: Matched within tolerance threshold
        if (taxDiff <= tolerance && taxableDiff <= tolerance)
        {
            return new ReconResult
            {
                Status = "MATCHED",
                BlockedItc = 0.00m,
                Notes = "Reconciled with 100% eligibility. Matches official portal records."
            };
        }

        // Case 3: Rate or Math Mismatch
        return new ReconResult
        {
            Status = "RATE_MISMATCH",
            BlockedItc = taxDiff,
            Notes = $"Variance detected: Books calculate ₹{bookTax} vs Portal ₹{portalTax.Value}."
        };
    }
}

4.2 Ingestion Controller (server/Controllers/InvoicesController.cs)
C#

using Microsoft.AspNetCore.Mvc;
using GSTRadar.Api.Services;

namespace GSTRadar.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly IReconEngine _recon;

    public InvoicesController(IReconEngine recon) => _recon = recon;

    [HttpPost("reconcile-scan")]
    public IActionResult ReconcileScan([FromBody] ScanReconRequest req)
    {
        var outcome = _recon.Evaluate(req.TaxableValue, req.TotalTax, req.PortalTaxable, req.PortalTax);
        
        string whatsappMsg = Uri.EscapeDataString(
            $"Namaste {req.VendorName},\n\nYeh notice Sharma & Associates (CA) ki taraf se hai. " +
            $"Aapka Invoice #{req.InvoiceNumber} portal GSTR-2B par missing hai jisse ₹{outcome.BlockedItc:N2} " +
            $"ka ITC block ho gaya hai. Kripya turant file karein."
        );

        return Ok(new
        {
            status = outcome.Status,
            blockedItc = outcome.BlockedItc,
            notes = outcome.Notes,
            whatsappUrl = $"[https://wa.me/](https://wa.me/){req.VendorPhone}?text={whatsappMsg}"
        });
    }
}

public record ScanReconRequest(
    string VendorName, 
    string VendorPhone, 
    string InvoiceNumber, 
    decimal TaxableValue, 
    decimal TotalTax, 
    decimal? PortalTaxable, 
    decimal? PortalTax
);

5. Frontend & Mobile Layer: mulanjs + Capacitor5.1 Universal Native Camera Service (client/src/services/cameraService.js)JavaScriptexport async function triggerCameraScan(onSuccess, onError) {
  const input = document.createElement("input");
  input.type = "file";
  input.accept = "image/*";
  input.setAttribute("capture", "environment"); // Direct back camera on Android & iOS

  input.onchange = async (event) => {
    const file = event.target.files[0];
    if (!file) return;

    const formData = new FormData();
    formData.append("receipt", file);

    try {
      // Local zero-egress OCR microservice
      const response = await fetch("[https://api.gstradar.local/api/invoices/process-ocr](https://api.gstradar.local/api/invoices/process-ocr)", {
        method: "POST",
        body: formData
      });
      const data = await response.json();
      onSuccess(data);
    } catch (err) {
      onError(err);
    }
  };

  input.click();
}
5.2 Native Container Packaging via CapacitorAapke mulanjs project root me execute karein:Bash# 1. Install Capacitor
npm install @capacitor/core @capacitor/cli @capacitor/camera @capacitor/filesystem

# 2. Initialize project metadata
npx cap init "GSTRadar AI" "com.gstradar.app" --web-dir dist

# 3. Add Android and iOS platforms
npm install @capacitor/android @capacitor/ios
npx cap add android
npx cap add ios

# 4. Sync web assets after every build
npm run build
npx cap sync

# 5. Open in Native IDEs
npx cap open android   # Generates Signed Android Bundle (.aab)
npx cap open ios       # Generates App Store Archive (.ipa)
6. Implementation Checklist & TimelineDayFocus AreaDeliverableDay 1PostgreSQL & Core EngineRun init.sql, implement .NET Core 9 ReconEngine unit tests.Day 2Local OCR MicroserviceDockerized FastAPI + PaddleOCR worker returning GSTIN & Tax values.Day 3mulanjs Frontend SetupIntegrate Option 1 Radar Shield SVG, Tailwind components, and Camera input.Day 4Live ReconciliationConnect frontend with .NET API, wire WhatsApp notice generator.Day 5Capacitor Sync & TestingBuild Android APK & test offline flight-mode receipt capture on real device.Day 6Pilot Pilot TestingDemo with 3 friendly local CA firms for feedback during active filing window.
