export const mockDb = {
  firm: {
    name: "Sharma & Associates",
    title: "GSTRecon Enterprise",
    subTitle: "Sharma & Associates (Chartered Accountants)",
    partner: "CA. Nitin Sharma (FCA)",
    plan: "Enterprise • 5 Devices Synced",
    filingPeriod: "Current Cycle",
    engineBadge: "Local AI 0.3s"
  },
  clients: [
    {
      id: "client-1",
      name: "Gupta Hardware & Plywood",
      gstin: "07AAACG9281M1ZR",
      contactPerson: "Rajesh Gupta",
      status: "ACTION_REQUIRED",
      invoices: [
        {
          id: "INV-101",
          vendorName: "Vikas Steels Pvt Ltd",
          vendorPhone: "+919876543210",
          invoiceNumber: "VS-901",
          totalAmount: 64900,
          itcAmount: 11682,
          taxRate: 18,
          status: "NOT_IN_2B",
          notes: "Bill booked in Books, but vendor has not filed GSTR-1. ₹11,682 ITC blocked."
        },
        {
          id: "INV-102",
          vendorName: "Balaji Cement Agency",
          vendorPhone: "+919812345678",
          invoiceNumber: "BCA-440",
          totalAmount: 38000,
          itcAmount: 3800,
          taxRate: 18,
          status: "RATE_MISMATCH",
          notes: "Invoice shows 18% GST, but 2B reflects 28% rate. Variance detected."
        },
        {
          id: "INV-103",
          vendorName: "Apex Paints & Chemicals",
          vendorPhone: "+919988776655",
          invoiceNumber: "AP-1102",
          totalAmount: 112000,
          itcAmount: 20160,
          taxRate: 18,
          status: "MATCHED",
          notes: "GSTR-2B exact reconciliation verified. Ready for ITC claim."
        },
        {
          id: "INV-104",
          vendorName: "Shree Krishna Electricals",
          vendorPhone: "+919123456789",
          invoiceNumber: "SKE-209",
          totalAmount: 24500,
          itcAmount: 4410,
          taxRate: 18,
          status: "MATCHED",
          notes: "Auto-reconciled with verified E-Way bill."
        }
      ]
    },
    {
      id: "client-2",
      name: "Radhika Sarees & Textiles",
      gstin: "08BBBCP4112K1Z9",
      contactPerson: "Manish Chhabra",
      status: "ACTION_REQUIRED",
      invoices: [
        {
          id: "INV-201",
          vendorName: "Surat Yarns & Dyes",
          vendorPhone: "+919777788888",
          invoiceNumber: "SYD-882",
          totalAmount: 85000,
          itcAmount: 4250,
          taxRate: 5,
          status: "NOT_IN_2B",
          notes: "Vendor return pending for Q2. Payment release put on hold."
        },
        {
          id: "INV-202",
          vendorName: "Metro Packaging Corporation",
          vendorPhone: "+919444455555",
          invoiceNumber: "MPC-19",
          totalAmount: 14200,
          itcAmount: 2556,
          taxRate: 18,
          status: "MATCHED",
          notes: "Fully verified against GSTR-2B filing."
        }
      ]
    },
    {
      id: "client-3",
      name: "Aggarwal Auto Spares",
      gstin: "06CCCDA5543J1Z2",
      contactPerson: "Sunil Aggarwal",
      status: "COMPLIANT",
      invoices: [
        {
          id: "INV-301",
          vendorName: "Hero Moto Genuine Distributors",
          vendorPhone: "+919333322222",
          invoiceNumber: "HMD-4001",
          totalAmount: 245000,
          itcAmount: 44100,
          taxRate: 18,
          status: "MATCHED",
          notes: "Reconciled with IRN QR-code validation."
        },
        {
          id: "INV-302",
          vendorName: "Castrol Industrial Lubricants",
          vendorPhone: "+919666655555",
          invoiceNumber: "CAS-77",
          totalAmount: 56000,
          itcAmount: 10080,
          taxRate: 18,
          status: "MATCHED",
          notes: "Direct B2B e-invoice matched."
        }
      ]
    }
  ],
  auditLogs: [
    {
      id: "LOG-5001",
      timestamp: "Today, 11:42 AM",
      action: "OCR_SCAN",
      user: "Junior Auditor (Nitin)",
      client: "Gupta Hardware",
      details: "Scanned paper invoice VS-901 via PaddleOCR. Extracted GSTIN 07AAACG9281M1ZR."
    },
    {
      id: "LOG-5002",
      timestamp: "Today, 11:43 AM",
      action: "RECON_MISMATCH",
      user: "System Engine",
      client: "Gupta Hardware",
      details: "Flagged invoice VS-901: Not found in GSTR-2B government data."
    },
    {
      id: "LOG-5003",
      timestamp: "Today, 10:15 AM",
      action: "GSTR2B_SYNC",
      user: "CA Office Desk",
      client: "Radhika Sarees",
      details: "Imported official GSTN monthly return file (2B_Oct2026.json)."
    },
    {
      id: "LOG-5004",
      timestamp: "Yesterday, 04:30 PM",
      action: "NOTICE_DISPATCHED",
      user: "Senior Partner (Sharma)",
      client: "Radhika Sarees",
      details: "Printable statutory deficiency notice PDF generated for Surat Yarns under Section 16(2)(aa)."
    }
  ]
};

export default mockDb;
