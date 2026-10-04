/**
 * GSTRadar AI - Report Export Service
 * Generates CA Audit Workpapers in CSV and JSON formats
 */

function generateDiscrepancyCsv(invoices) {
  const headers = [
    'Vendor Name',
    'Vendor GSTIN',
    'Invoice Number',
    'Invoice Date',
    'Taxable Value (INR)',
    'Book Tax Amount (INR)',
    'Recon Status',
    'Blocked ITC (INR)',
    'Statutory Notes'
  ];

  const rows = invoices.map(inv => [
    `"${inv.vendorName.replace(/"/g, '""')}"`,
    `"${inv.vendorGstin}"`,
    `"${inv.invoiceNumber}"`,
    `"${inv.invoiceDate}"`,
    inv.taxableValue.toFixed(2),
    inv.taxAmount.toFixed(2),
    `"${inv.reconStatus}"`,
    inv.blockedItc.toFixed(2),
    `"${(inv.notes || '').replace(/"/g, '""')}"`
  ]);

  return [headers.join(','), ...rows.map(r => r.join(','))].join('\n');
}

module.exports = { generateDiscrepancyCsv };
