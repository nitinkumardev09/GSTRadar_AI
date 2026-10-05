-- ====================================================================
-- GSTRadar AI: Seed Data Script
-- Populates demo CA firm, partner user, subscription, client, and invoices
-- ====================================================================

-- 1. Insert Demo CA Firm
INSERT INTO firms (id, firm_name, frn, city, contact_phone)
VALUES (
    'f1111111-1111-1111-1111-111111111111',
    'Sharma & Associates',
    '014529N',
    'New Delhi',
    '+919876543200'
) ON CONFLICT (frn) DO NOTHING;

-- 2. Insert Demo CA Partner User (Password: "AuditSecure2026!")
INSERT INTO users (id, firm_id, full_name, email, password_hash, role, avatar)
VALUES (
    'b1111111-1111-1111-1111-111111111111',
    'f1111111-1111-1111-1111-111111111111',
    'CA Nitin Sharma',
    'sharma.ca@firm.in',
    'AQAAAAIAAYagAAAAEOc7GqXfG9...$2a$12$securehashsampledemo',
    'PARTNER',
    'NS'
) ON CONFLICT (email) DO NOTHING;

-- 3. Insert Demo B2B Subscription (Firm Pro Plan)
INSERT INTO subscriptions (
    id, firm_id, plan_tier, billing_cycle, price, scans_quota, scans_used, status, renewal_date
)
VALUES (
    'd1111111-1111-1111-1111-111111111111',
    'f1111111-1111-1111-1111-111111111111',
    'FIRM_PRO',
    'MONTHLY',
    2999.00,
    2500,
    142,
    'ACTIVE',
    CURRENT_TIMESTAMP + INTERVAL '30 days'
) ON CONFLICT (id) DO NOTHING;

-- 4. Insert Demo CA Client (Linked to Firm)
INSERT INTO clients (id, firm_id, trade_name, legal_name, gstin, contact_phone)
VALUES (
    'c1111111-1111-1111-1111-111111111111',
    'f1111111-1111-1111-1111-111111111111',
    'Rajesh Trading Co.',
    'Rajesh Trading Private Limited',
    '07AAAAA0000A1Z5',
    '+919876543210'
) ON CONFLICT (gstin) DO NOTHING;

-- 5. Insert Sample Invoices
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

-- 6. Insert Discrepancy Records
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
    'PENDING'
) ON CONFLICT DO NOTHING;

-- 7. Insert Audit Trail Entry
INSERT INTO audit_logs (client_id, action, details)
VALUES (
    'c1111111-1111-1111-1111-111111111111',
    'RECON_INITIALIZED',
    'Initial batch run completed for September 2026. 3 invoices processed, 2 discrepancies flagged under Section 16(2)(aa).'
);

-- 8. Insert CA Reviews & Endorsements
INSERT INTO reviews (author, firm, city, rating, comment, created_at)
VALUES
(
    'CA Rajesh Gupta, Partner',
    'R. Gupta & Co. (FRN: 009821N)',
    'New Delhi',
    5,
    'Saved our clients ₹14.8 Lakhs in ineligible ITC claims in our first audit run. The 1-click statutory defect notice PDF recovered 90% of missing invoices before GSTR-3B filing.',
    '2026-10-02 10:00:00+05:30'
),
(
    'CA Meenakshi Sundaram, FCA',
    'Sundaram & Associates (FRN: 021456S)',
    'Chennai',
    5,
    'The zero cloud egress architecture is a massive relief for DPDP Act 2023 compliance. Client financial books never leave the CA workstation.',
    '2026-09-28 14:30:00+05:30'
),
(
    'CA Pawan Agarwal, DISA (ICAI)',
    'Agarwal & Co. Tax Consultants',
    'Mumbai',
    5,
    'Local PaddleOCR parses handwritten fuel and logistics receipts in under 1 second without per-token vision API charges. Incredible 95% margin design.',
    '2026-09-24 16:15:00+05:30'
) ON CONFLICT DO NOTHING;
