-- ====================================================================
-- GSTRadar AI: Seed Data Script
-- Populates demo CA client, test invoices, and discrepancy scenarios
-- ====================================================================

-- 1. Insert Demo CA Client
INSERT INTO clients (id, trade_name, legal_name, gstin, contact_phone)
VALUES (
    'c1111111-1111-1111-1111-111111111111',
    'Rajesh Trading Co.',
    'Rajesh Trading Private Limited',
    '07AAAAA0000A1Z5',
    '+919876543210'
) ON CONFLICT (gstin) DO NOTHING;

-- 2. Insert Sample Invoices
INSERT INTO invoices (
    id, client_id, vendor_gstin, vendor_name, vendor_phone, 
    invoice_number, invoice_date, taxable_value, cgst_amount, sgst_amount, 
    igst_amount, total_amount, recon_status, blocked_itc
)
VALUES
(
    'a1111111-1111-1111-1111-111111111111',
    'c1111111-1111-1111-1111-111111111111',
    '07AAACA1234F1Z8',
    'Apex Industrial Steels',
    '9876543210',
    'INV-2024-884',
    '2026-09-18',
    245000.00,
    22050.00,
    22050.00,
    0.00,
    289100.00,
    'NOT_IN_2B',
    44100.00
),
(
    'a2222222-2222-2222-2222-222222222222',
    'c1111111-1111-1111-1111-111111111111',
    '06BBBCL5678K1Z2',
    'Shree Balaji Logistics',
    '9812345678',
    'SBL/9921',
    '2026-09-20',
    180000.00,
    10800.00,
    10800.00,
    0.00,
    201600.00,
    'RATE_MISMATCH',
    5400.00
),
(
    'a3333333-3333-3333-3333-333333333333',
    'c1111111-1111-1111-1111-111111111111',
    '08CCCCM9012N1Z4',
    'Kaveri Polymers Ltd',
    '9988776655',
    'KPL/OCT/014',
    '2026-09-22',
    320000.00,
    0.00,
    0.00,
    57600.00,
    377600.00,
    'MATCHED',
    0.00
) ON CONFLICT DO NOTHING;

-- 3. Insert Discrepancy Records
INSERT INTO discrepancies (
    invoice_id, client_id, mismatch_type, blocked_itc, notes, notice_status
)
VALUES
(
    'a1111111-1111-1111-1111-111111111111',
    'c1111111-1111-1111-1111-111111111111',
    'NOT_IN_2B',
    44100.00,
    'Vendor did not file GSTR-1 for Sep 2026. Complete ITC blocked under Sec 16(2)(aa).',
    'PENDING'
),
(
    'a2222222-2222-2222-2222-222222222222',
    'c1111111-1111-1111-1111-111111111111',
    'RATE_MISMATCH',
    5400.00,
    'Rate mismatch: Books charged 18% vs Portal 12%. Variance ₹5,400 blocked.',
    'SENT'
);

-- 4. Initial Audit Log
INSERT INTO audit_logs (client_id, action, details)
VALUES (
    'c1111111-1111-1111-1111-111111111111',
    'PORTFOLIO_INIT',
    'Client profile and initial GSTR-2B reconciliation batch seeded.'
);
