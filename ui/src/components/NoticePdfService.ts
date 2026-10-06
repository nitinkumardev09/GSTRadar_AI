/**
 * NoticePdfService.ts
 * Generates and triggers printable/downloadable PDF Statutory Defect Notices
 * under Section 16(2)(aa) of CGST Act 2017 & Rule 36(4).
 * Also handles professional CA email dispatch.
 */

export interface InvoiceDefectRecord {
  id: string;
  vendorName: string;
  vendorGstin: string;
  vendorPhone?: string;
  invoiceNumber: string;
  invoiceDate: string;
  taxableValue: number;
  booksTax: number;
  portalTax: string | number;
  status: string;
  blockedItc: number;
  notes?: string;
}

export interface CaFirmHeaderInfo {
  firmName: string;
  frn: string;
  partnerName: string;
  city?: string;
  email?: string;
}

export interface TaxpayerClientInfo {
  tradeName: string;
  legalName?: string;
  gstin: string;
}

export class NoticePdfService {
  /**
   * Generates a printable legal notice HTML window that automatically calls window.print()
   * so the CA can directly Save as PDF or print to legal stationery.
   */
  public static openPrintableNoticePdf(
    inv: InvoiceDefectRecord,
    firm: CaFirmHeaderInfo,
    client: TaxpayerClientInfo
  ): void {
    const printWindow = window.open('', '_blank', 'width=900,height=1000');
    if (!printWindow) {
      alert('Popup blocker prevented opening the printable PDF notice. Please allow popups for this CA terminal.');
      return;
    }

    const todayStr = new Date().toLocaleDateString('en-IN', {
      day: '2-digit',
      month: 'short',
      year: 'numeric'
    });
    const dinCode = `DIN-2026-${inv.invoiceNumber.replace(/[^A-Za-z0-9]/g, '')}-${Date.now().toString().slice(-4)}`;

    const htmlContent = `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8">
  <title>Statutory ITC Notice - ${inv.invoiceNumber} - ${inv.vendorName}</title>
  <style>
    @page { size: A4 portrait; margin: 15mm; }
    body {
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif;
      color: #0f172a;
      line-height: 1.5;
      margin: 0;
      padding: 1.5rem;
      font-size: 0.8125rem;
      background: #ffffff;
    }
    .header {
      display: flex;
      justify-content: space-between;
      border-bottom: 0.125rem solid #0f172a;
      padding-bottom: 0.75rem;
      margin-bottom: 1.25rem;
    }
    .firm-name {
      font-size: 1.25rem;
      font-weight: 800;
      color: #0f172a;
      letter-spacing: -0.02em;
    }
    .firm-sub {
      font-size: 0.6875rem;
      color: #475569;
      font-weight: 600;
    }
    .doc-title {
      text-align: center;
      margin: 1.125rem 0;
      padding: 0.625rem;
      background: #f1f5f9;
      border: 0.0625rem solid #cbd5e1;
      border-radius: 0.375rem;
    }
    .doc-title h2 {
      margin: 0;
      font-size: 0.9375rem;
      color: #b91c1c;
      text-transform: uppercase;
      letter-spacing: 0.04em;
    }
    .doc-title p {
      margin: 0.25rem 0 0 0;
      font-size: 0.6875rem;
      color: #334155;
      font-weight: 600;
    }
    .meta-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 1rem;
      margin-bottom: 1.25rem;
      background: #f8fafc;
      border: 0.0625rem solid #e2e8f0;
      border-radius: 0.375rem;
      padding: 0.75rem;
    }
    .meta-col strong {
      display: block;
      color: #1e293b;
      margin-bottom: 0.25rem;
      font-size: 0.75rem;
    }
    table.data-table {
      width: 100%;
      border-collapse: collapse;
      margin: 1.25rem 0;
      font-size: 0.75rem;
    }
    table.data-table th, table.data-table td {
      border: 0.0625rem solid #cbd5e1;
      padding: 0.5rem 0.625rem;
      text-align: left;
    }
    table.data-table th {
      background: #f1f5f9;
      font-weight: 700;
      color: #1e293b;
    }
    table.data-table td.amount {
      text-align: right;
      font-family: ui-monospace, monospace;
      font-weight: 600;
    }
    .notice-box {
      background: #fffbeb;
      border-left: 0.25rem solid #d97706;
      border-right: 0.0625rem solid #fde68a;
      border-top: 0.0625rem solid #fde68a;
      border-bottom: 0.0625rem solid #fde68a;
      padding: 0.75rem 1rem;
      border-radius: 0 0.375rem 0.375rem 0;
      margin: 1.25rem 0;
    }
    .notice-box h4 {
      margin: 0 0 0.375rem 0;
      color: #92400e;
      font-size: 0.8125rem;
    }
    .notice-box p {
      margin: 0;
      font-size: 0.75rem;
      color: #78350f;
    }
    .sig-section {
      margin-top: 2.5rem;
      display: flex;
      justify-content: space-between;
      align-items: flex-end;
    }
    .stamp-box {
      border: 0.0625rem dashed #94a3b8;
      padding: 0.75rem 1.25rem;
      border-radius: 0.375rem;
      text-align: center;
      color: #64748b;
      font-size: 0.6875rem;
    }
    .print-bar {
      margin-bottom: 1rem;
      padding: 0.625rem;
      background: #2563eb;
      color: #ffffff;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-radius: 0.375rem;
    }
    .btn-print {
      background: #ffffff;
      color: #2563eb;
      border: none;
      font-weight: 700;
      padding: 0.375rem 1rem;
      border-radius: 0.25rem;
      cursor: pointer;
    }
    @media print {
      .print-bar { display: none; }
      body { padding: 0; }
    }
  </style>
</head>
<body>
  <div class="print-bar">
    <span><strong>GSTRadar AI Legal Terminal</strong> &bull; Section 16(2)(aa) Statutory Notice Preview</span>
    <button class="btn-print" onclick="window.print()">Print / Save PDF</button>
  </div>

  <div class="header">
    <div>
      <div class="firm-name">${firm.firmName}</div>
      <div class="firm-sub">Chartered Accountants &bull; ICAI FRN: ${firm.frn} &bull; City: ${firm.city || 'New Delhi'}</div>
    </div>
    <div style="text-align: right; font-size: 0.75rem;">
      <div><strong>Date:</strong> ${todayStr}</div>
      <div><strong>DIN:</strong> <span style="font-family: monospace;">${dinCode}</span></div>
    </div>
  </div>

  <div class="doc-title">
    <h2>FORMAL INTIMATION OF ITC DISCREPANCY UNDER RULE 36(4) &amp; SECTION 16(2)(aa)</h2>
    <p>Mandatory Statutory Demand for Return Rectification &bull; Central Goods and Services Tax Act, 2017</p>
  </div>

  <div class="meta-grid">
    <div class="meta-col">
      <strong>TO (DEFAULTING SUPPLIER):</strong>
      <div><strong>M/s ${inv.vendorName}</strong></div>
      <div>GSTIN: <span style="font-family: monospace; font-weight: 700;">${inv.vendorGstin}</span></div>
      ${inv.vendorPhone ? `<div>Contact: ${inv.vendorPhone}</div>` : ''}
    </div>
    <div class="meta-col">
      <strong>ON BEHALF OF OUR RECIPIENT CLIENT:</strong>
      <div><strong>${client.legalName || client.tradeName}</strong></div>
      <div>Trade Name: ${client.tradeName}</div>
      <div>GSTIN: <span style="font-family: monospace; font-weight: 700;">${client.gstin}</span></div>
    </div>
  </div>

  <p>Dear Sir/Madam,</p>
  <p>
    Upon conducting statutory reconciliation of our client's purchase register against the official 
    <strong>GSTR-2B statement</strong> published on the GST Portal, discrepancy has been detected in 
    the outward supplies reported by your entity.
  </p>

  <table class="data-table">
    <thead>
      <tr>
        <th>Invoice Number</th>
        <th>Date</th>
        <th style="text-align: right;">Taxable Value</th>
        <th style="text-align: right;">Tax in Books</th>
        <th style="text-align: right;">Tax in GSTR-2B</th>
        <th style="text-align: right;">Blocked ITC</th>
      </tr>
    </thead>
    <tbody>
      <tr>
        <td style="font-weight: 700; font-family: monospace;">${inv.invoiceNumber}</td>
        <td>${inv.invoiceDate}</td>
        <td class="amount">₹${inv.taxableValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
        <td class="amount">₹${inv.booksTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
        <td class="amount" style="color: #dc2626;">${typeof inv.portalTax === 'number' ? '₹' + inv.portalTax.toLocaleString('en-IN', { minimumFractionDigits: 2 }) : inv.portalTax}</td>
        <td class="amount" style="color: #b91c1c; font-weight: 800; background: #fee2e2;">
          ₹${inv.blockedItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
        </td>
      </tr>
    </tbody>
  </table>

  <div class="notice-box">
    <h4>STATUTORY CONSEQUENCE UNDER SECTION 16(2)(aa) OF CGST ACT, 2017:</h4>
    <p>
      Under the mandate of Section 16(2)(aa) inserted via Finance Act 2021 read with Rule 36(4), no recipient 
      is legally entitled to avail Input Tax Credit unless the details of such invoice have been furnished by the 
      supplier in Form GSTR-1 and communicated in Form GSTR-2B. Because of your non-filing/under-reporting, 
      credit of <strong>₹${inv.blockedItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</strong> stands legally blocked.
    </p>
  </div>

  <p>
    You are hereby requested to rectify this discrepancy by filing or amending your Form GSTR-1 within 7 business days. 
    Failure to do so will compel our client to hold equivalent pending commercial disbursements and claim 
    applicable penal interest under Section 50(3).
  </p>

  <div class="sig-section">
    <div class="stamp-box">
      <strong>OFFICIALLY AUDITED &amp; GENERATED</strong><br>
      GSTRadar AI Zero Cloud Egress Engine<br>
      DPDP Act 2023 Certified
    </div>
    <div style="text-align: right;">
      <div style="font-size: 0.8125rem; font-weight: 700;">For ${firm.firmName}</div>
      <div style="font-size: 0.75rem; color: #475569; margin: 1.875rem 0 0.25rem 0;">(Authorized Signatory / Partner)</div>
      <div style="font-weight: 700; color: #0f172a;">${firm.partnerName}</div>
      <div style="font-size: 0.6875rem; color: #64748b;">Chartered Accountants (FRN: ${firm.frn})</div>
    </div>
  </div>
</body>
</html>`;

    printWindow.document.open();
    printWindow.document.write(htmlContent);
    printWindow.document.close();
  }

  /**
   * Generates a batch PDF containing all defaulted invoices for the active client.
   */
  public static openBatchPrintableNoticePdf(
    invoices: InvoiceDefectRecord[],
    firm: CaFirmHeaderInfo,
    client: TaxpayerClientInfo
  ): void {
    const defectiveInvoices = invoices.filter(i => i.status !== 'MATCHED');
    if (defectiveInvoices.length === 0) {
      alert('All invoices for this client are 100% matched with GSTR-2B! No defect notices required.');
      return;
    }

    const printWindow = window.open('', '_blank', 'width=950,height=1000');
    if (!printWindow) {
      alert('Popup blocker prevented opening the batch PDF notice. Please allow popups.');
      return;
    }

    const todayStr = new Date().toLocaleDateString('en-IN', {
      day: '2-digit',
      month: 'short',
      year: 'numeric'
    });
    const totalBlocked = defectiveInvoices.reduce((sum, inv) => sum + inv.blockedItc, 0);

    const rowsHtml = defectiveInvoices.map((inv, idx) => `
      <tr>
        <td>${idx + 1}</td>
        <td><strong>${inv.vendorName}</strong><br><span style="font-family: monospace; font-size: 0.6875rem;">${inv.vendorGstin}</span></td>
        <td style="font-family: monospace; font-weight: 600;">${inv.invoiceNumber}</td>
        <td>${inv.invoiceDate}</td>
        <td class="amount">₹${inv.booksTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
        <td class="amount" style="color: #dc2626;">${typeof inv.portalTax === 'number' ? '₹' + inv.portalTax.toLocaleString('en-IN', { minimumFractionDigits: 2 }) : inv.portalTax}</td>
        <td class="amount" style="color: #b91c1c; font-weight: 800; background: #fee2e2;">
          ₹${inv.blockedItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
        </td>
      </tr>
    `).join('');

    const htmlContent = `<!DOCTYPE html>
<html lang="en">
<head>
  <meta charset="UTF-8">
  <title>Batch Statutory Defect Notices - ${client.tradeName}</title>
  <style>
    @page { size: A4 landscape; margin: 12mm; }
    body {
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif;
      color: #0f172a;
      line-height: 1.5;
      margin: 0;
      padding: 1.5rem;
      font-size: 0.75rem;
    }
    .header {
      display: flex;
      justify-content: space-between;
      border-bottom: 0.125rem solid #0f172a;
      padding-bottom: 0.75rem;
      margin-bottom: 1rem;
    }
    .firm-name { font-size: 1.125rem; font-weight: 800; }
    .print-bar {
      margin-bottom: 1rem;
      padding: 0.625rem;
      background: #2563eb;
      color: #ffffff;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-radius: 0.375rem;
    }
    .btn-print {
      background: #ffffff;
      color: #2563eb;
      border: none;
      font-weight: 700;
      padding: 0.375rem 1rem;
      border-radius: 0.25rem;
      cursor: pointer;
    }
    table.data-table {
      width: 100%;
      border-collapse: collapse;
      margin: 1rem 0;
    }
    table.data-table th, table.data-table td {
      border: 0.0625rem solid #cbd5e1;
      padding: 0.5rem 0.625rem;
    }
    table.data-table th { background: #f1f5f9; font-weight: 700; }
    table.data-table td.amount { text-align: right; font-family: ui-monospace, monospace; }
    @media print { .print-bar { display: none; } body { padding: 0; } }
  </style>
</head>
<body>
  <div class="print-bar">
    <span><strong>GSTRadar AI Legal Terminal</strong> &bull; Batch Section 16(2)(aa) Defect Notice (${defectiveInvoices.length} Defaulting Suppliers)</span>
    <button class="btn-print" onclick="window.print()">Print / Save PDF</button>
  </div>
  <div class="header">
    <div>
      <div class="firm-name">${firm.firmName}</div>
      <div style="font-size: 0.6875rem; color: #475569;">Chartered Accountants &bull; ICAI FRN: ${firm.frn}</div>
    </div>
    <div style="text-align: right;">
      <div><strong>Date:</strong> ${todayStr}</div>
      <div><strong>Client:</strong> ${client.tradeName} (${client.gstin})</div>
    </div>
  </div>
  <h3 style="color: #b91c1c; margin-top: 0;">BATCH STATUTORY DEFECT SCHEDULE &bull; SECTION 16(2)(aa) OF CGST ACT, 2017</h3>
  <table class="data-table">
    <thead>
      <tr>
        <th>#</th>
        <th>Defaulting Supplier &amp; GSTIN</th>
        <th>Invoice No</th>
        <th>Date</th>
        <th style="text-align: right;">Books ITC</th>
        <th style="text-align: right;">GSTR-2B Status</th>
        <th style="text-align: right;">Blocked ITC</th>
      </tr>
    </thead>
    <tbody>
      ${rowsHtml}
    </tbody>
    <tfoot>
      <tr style="background: #f8fafc; font-weight: 800;">
        <td colspan="6" style="text-align: right;">TOTAL BLOCKED CASH CREDIT:</td>
        <td class="amount" style="color: #b91c1c; font-size: 0.8125rem;">₹${totalBlocked.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</td>
      </tr>
    </tfoot>
  </table>
  <div style="margin-top: 1.875rem; display: flex; justify-content: space-between;">
    <div>Certified under Section 16(2)(aa) CGST Act &bull; GSTRadar AI Audit Terminal</div>
    <div style="text-align: right;">
      <strong>For ${firm.firmName}</strong><br>
      ${firm.partnerName} &bull; FRN: ${firm.frn}
    </div>
  </div>
</body>
</html>`;

    printWindow.document.open();
    printWindow.document.write(htmlContent);
    printWindow.document.close();
  }

  /**
   * Opens user's default email client with a pre-filled professional Section 16(2)(aa) notice.
   */
  public static dispatchEmailNotice(
    inv: InvoiceDefectRecord,
    firm: CaFirmHeaderInfo,
    client: TaxpayerClientInfo,
    recipientEmail?: string
  ): void {
    const to = recipientEmail || '';
    const subject = encodeURIComponent(
      `STATUTORY NOTICE: Rectification of GST Discrepancy under Section 16(2)(aa) - Inv #${inv.invoiceNumber} - M/s ${inv.vendorName}`
    );
    const bodyText = encodeURIComponent(
`To: Finance & Taxation Department,
M/s ${inv.vendorName}
GSTIN: ${inv.vendorGstin}

Subject: Urgent Rectification of Discrepancy under Section 16(2)(aa) of CGST Act, 2017 - Invoice #${inv.invoiceNumber}

Dear Sir/Madam,

This statutory intimation is dispatched by ${firm.firmName} (Chartered Accountants, ICAI FRN: ${firm.frn}) on behalf of our client ${client.tradeName} (GSTIN: ${client.gstin}).

During statutory reconciliation against the official GSTR-2B statement published on the GST Portal, the following discrepancy was identified:

- Invoice Number: ${inv.invoiceNumber}
- Invoice Date: ${inv.invoiceDate}
- Taxable Value: ₹${inv.taxableValue.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
- Tax Amount as per Books: ₹${inv.booksTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}
- Tax Communicated in GSTR-2B: ${typeof inv.portalTax === 'number' ? '₹' + inv.portalTax.toLocaleString('en-IN', { minimumFractionDigits: 2 }) : inv.portalTax}
- Impacted Blocked ITC: ₹${inv.blockedItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}

STATUTORY MANDATE:
Under Section 16(2)(aa) of the CGST Act 2017 read with Rule 36(4), no recipient taxpayer is legally permitted to claim Input Tax Credit unless the details thereof have been furnished by the supplier in Form GSTR-1 and reflected in Form GSTR-2B.

ACTION REQUIRED:
Please ensure your Form GSTR-1 for the relevant period is filed or amended immediately within 7 working days to upload this invoice. 

Kindly treat this with statutory priority.

Yours faithfully,
${firm.partnerName}
Partner, ${firm.firmName}
Chartered Accountants • FRN: ${firm.frn}
(Dispatched via GSTRadar AI Legal Terminal • Zero Cloud Egress • DPDP Act 2023 Certified)
`
    );

    window.location.href = `mailto:${to}?subject=${subject}&body=${bodyText}`;
  }
}
