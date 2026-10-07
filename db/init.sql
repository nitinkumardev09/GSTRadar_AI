-- ====================================================================
-- GSTRadar AI: PostgreSQL Schema Initialization Script
-- Conforms to Section 16(2)(aa) CGST Act 2017 & DPDP Act 2023 Rules
-- Includes Authentication, CA Firm Profiles & B2B Subscriptions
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

DO $$ BEGIN
    CREATE TYPE user_role_enum AS ENUM ('PARTNER', 'ARTICLE_ASSISTANT', 'ADMIN');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE plan_tier_enum AS ENUM ('STARTER', 'FIRM_PRO', 'ENTERPRISE');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

DO $$ BEGIN
    CREATE TYPE sub_status_enum AS ENUM ('ACTIVE', 'EXPIRED', 'PAST_DUE', 'CANCELLED');
EXCEPTION
    WHEN duplicate_object THEN null;
END $$;

-- 1. CA Firms (ICAI Registered Firm Profiles)
CREATE TABLE IF NOT EXISTS firms (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    firm_name VARCHAR(255) NOT NULL,
    frn VARCHAR(20) NOT NULL UNIQUE, -- ICAI Firm Registration Number (e.g. '014529N')
    city VARCHAR(100),
    contact_phone VARCHAR(20),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- 2. Users (Login & Registration for CA Partners & Article Assistants)
CREATE TABLE IF NOT EXISTS users (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    firm_id UUID REFERENCES firms(id) ON DELETE CASCADE,
    full_name VARCHAR(255) NOT NULL,
    email VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    role user_role_enum DEFAULT 'ARTICLE_ASSISTANT',
    avatar VARCHAR(10) DEFAULT 'CA',
    is_active BOOLEAN DEFAULT TRUE,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- 3. Subscriptions (Plan Tiers, Quota & Billing Cycle)
CREATE TABLE IF NOT EXISTS subscriptions (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    firm_id UUID NOT NULL REFERENCES firms(id) ON DELETE CASCADE,
    plan_tier plan_tier_enum NOT NULL DEFAULT 'FIRM_PRO',
    billing_cycle VARCHAR(20) NOT NULL DEFAULT 'MONTHLY',
    price NUMERIC(10,2) NOT NULL DEFAULT 2999.00,
    scans_quota INT NOT NULL DEFAULT 2500,
    scans_used INT NOT NULL DEFAULT 0,
    status sub_status_enum NOT NULL DEFAULT 'ACTIVE',
    start_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    renewal_date TIMESTAMPTZ NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- 4. Client Portfolio (Businesses under CA audit - Multi-Tenant)
CREATE TABLE IF NOT EXISTS clients (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    firm_id UUID REFERENCES firms(id) ON DELETE CASCADE,
    trade_name VARCHAR(255) NOT NULL,
    legal_name VARCHAR(255) NOT NULL,
    gstin CHAR(15) NOT NULL UNIQUE,
    pan CHAR(10) GENERATED ALWAYS AS (SUBSTRING(gstin FROM 3 FOR 10)) STORED,
    contact_phone VARCHAR(15),
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    modified_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    deleted_by VARCHAR(100),
    is_deleted BOOLEAN DEFAULT FALSE,
    deleted_at TIMESTAMPTZ,
    CONSTRAINT chk_gstin CHECK (gstin ~ '^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z]{1}[1-9A-Z]{1}Z[0-9A-Z]{1}$')
);

-- 5. Scanned Invoices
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
    blocked_itc NUMERIC(12,2) NOT NULL DEFAULT 0.00,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    modified_date TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP,
    deleted_by VARCHAR(100),
    is_deleted BOOLEAN DEFAULT FALSE,
    deleted_at TIMESTAMPTZ,
    CONSTRAINT uq_inv_entry UNIQUE (client_id, vendor_gstin, invoice_number, invoice_date)
);

-- 6. Discrepancies (Tax & ITC Variance Tracker)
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

-- 7. Immutable Audit Trail (DPDP Act Compliance Rule)
CREATE TABLE IF NOT EXISTS audit_logs (
    id BIGSERIAL PRIMARY KEY,
    client_id UUID REFERENCES clients(id),
    action VARCHAR(50) NOT NULL,
    details TEXT NOT NULL,
    performed_by VARCHAR(100) DEFAULT 'Chartered Accountant',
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

-- 8. CA Reviews & Endorsements
CREATE TABLE IF NOT EXISTS reviews (
    id UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    user_id UUID REFERENCES users(id) ON DELETE SET NULL,
    author VARCHAR(255) NOT NULL,
    firm VARCHAR(255) NOT NULL,
    city VARCHAR(100),
    rating INT NOT NULL CHECK (rating >= 1 AND rating <= 5),
    comment TEXT NOT NULL,
    created_at TIMESTAMPTZ DEFAULT CURRENT_TIMESTAMP
);

-- Production Query Indexes
CREATE INDEX IF NOT EXISTS idx_users_email ON users (email);
CREATE INDEX IF NOT EXISTS idx_firms_frn ON firms (frn);
CREATE INDEX IF NOT EXISTS idx_clients_firm ON clients (firm_id);
CREATE INDEX IF NOT EXISTS idx_invoices_recon ON invoices (client_id, recon_status);
CREATE INDEX IF NOT EXISTS idx_discrepancies_pending ON discrepancies (client_id, notice_status) WHERE notice_status != 'RESOLVED';
