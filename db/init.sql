-- ====================================================================
-- GSTRadar AI: PostgreSQL Schema Initialization Script
-- Conforms to Section 16(2)(aa) CGST Act 2017 & DPDP Act 2023 Rules
-- ====================================================================

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Strict Enum Domains
DO $$ BEGIN
    CREATE TYPE recon_status_enum AS ENUM ('MATCHED', 'NOT_IN_2B', 'RATE_MISMATCH', 'VALUE_VARIANCE');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE notice_status_enum AS ENUM ('PENDING', 'SENT', 'RESOLVED');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

-- 1. Client Portfolio (Businesses under CA audit)
CREATE TABLE IF NOT EXISTS clients (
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
CREATE TABLE IF NOT EXISTS invoices (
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
CREATE TABLE IF NOT EXISTS discrepancies (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    invoice_id UUID NOT NULL REFERENCES invoices(id) ON DELETE CASCADE,
    client_id UUID NOT NULL REFERENCES clients(id) ON DELETE CASCADE,
    mismatch_type recon_status_enum NOT NULL,
    blocked_itc NUMERIC(12,2) NOT NULL,
    notes TEXT,
    notice_status notice_status_enum DEFAULT 'PENDING',
    detected_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- 4. Immutable Audit Trail (DPDP Act Compliance Rule)
CREATE TABLE IF NOT EXISTS audit_logs (
    id BIGSERIAL PRIMARY KEY,
    client_id UUID REFERENCES clients(id),
    action VARCHAR(50) NOT NULL,
    details TEXT NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- Immutability rules to prevent altering audit history
DO $$ BEGIN
    CREATE RULE no_update_audit AS ON UPDATE TO audit_logs DO INSTEAD NOTHING;
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE RULE no_delete_audit AS ON DELETE TO audit_logs DO INSTEAD NOTHING;
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

-- Production Query Indexes
CREATE INDEX IF NOT EXISTS idx_invoices_recon ON invoices (client_id, recon_status);
CREATE INDEX IF NOT EXISTS idx_discrepancies_pending ON discrepancies (client_id, notice_status) WHERE notice_status != 'RESOLVED';
