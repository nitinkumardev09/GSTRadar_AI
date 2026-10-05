/**
 * ReconGridModule.ts
 * Module for configuring and managing the Statutory Reconciliation Table (MulanGrid).
 * Handles column definitions, status chips, action delegates, and metrics calculations.
 */

import { NoticePdfService, InvoiceDefectRecord, CaFirmHeaderInfo, TaxpayerClientInfo } from './NoticePdfService';

export interface ReconGridCallbacks {
  onDownloadPdf: (invoice: InvoiceDefectRecord) => void;
  onEmailNotice: (invoice: InvoiceDefectRecord) => void;
  onShowToast: (msg: string, type: 'info' | 'success' | 'error') => void;
}

export class ReconGridModule {
  /**
   * Builds the MulanGrid columns configuration for Section 16(2)(aa) audit table.
   */
  public static getGridColumns(callbacks: ReconGridCallbacks) {
    return [
      {
        field: 'vendor',
        header: 'SUPPLIER / GSTIN',
        width: '24%',
        render: (row: InvoiceDefectRecord) => {
          return `
            <div class="grid-vendor-cell">
              <span class="vendor-name-label">${row.vendorName}</span>
              <span class="vendor-gstin-code font-mono">${row.vendorGstin}</span>
            </div>
          `;
        }
      },
      {
        field: 'invoice',
        header: 'INVOICE REF',
        width: '18%',
        render: (row: InvoiceDefectRecord) => {
          return `
            <div class="grid-inv-cell font-mono">
              <span class="inv-num-label">${row.invoiceNumber}</span>
              <span class="inv-date-sub">${row.invoiceDate}</span>
            </div>
          `;
        }
      },
      {
        field: 'booksTax',
        header: 'PURCHASE ITC',
        width: '14%',
        align: 'right',
        render: (row: InvoiceDefectRecord) => {
          return `<span class="grid-val font-mono">₹${row.booksTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}</span>`;
        }
      },
      {
        field: 'portalTax',
        header: 'GSTR-2B PORTAL',
        width: '14%',
        align: 'right',
        render: (row: InvoiceDefectRecord) => {
          const isMatched = row.status === 'MATCHED';
          const valStr = typeof row.portalTax === 'number' 
            ? `₹${row.portalTax.toLocaleString('en-IN', { minimumFractionDigits: 2 })}` 
            : row.portalTax;
          return `<span class="grid-val font-mono ${isMatched ? 'portal-val-matched' : 'portal-val-missing'}">${valStr}</span>`;
        }
      },
      {
        field: 'status',
        header: 'STATUTORY STATUS',
        width: '15%',
        align: 'center',
        render: (row: InvoiceDefectRecord) => {
          if (row.status === 'MATCHED') {
            return '<span class="status-chip chip-emerald"><i class="ph-bold ph-check-circle"></i> MATCHED</span>';
          }
          if (row.status === 'RATE_MISMATCH') {
            return '<span class="status-chip chip-amber"><i class="ph-bold ph-warning"></i> RATE MISMATCH</span>';
          }
          return '<span class="status-chip chip-rose"><i class="ph-bold ph-x-circle"></i> NOT IN 2B</span>';
        }
      },
      {
        field: 'actions',
        header: 'RECOVERY ACTION',
        width: '15%',
        align: 'center',
        render: (row: InvoiceDefectRecord) => {
          if (row.status === 'MATCHED') {
            return '<span class="verified-ok-pill"><i class="ph-bold ph-shield-check"></i> 100% Eligible</span>';
          }

          // Register global window helper for row button clicks
          if (typeof window !== 'undefined') {
            (window as any).__gstradar_actions = (window as any).__gstradar_actions || {};
            (window as any).__gstradar_actions[`pdf_${row.id}`] = () => callbacks.onDownloadPdf(row);
            (window as any).__gstradar_actions[`email_${row.id}`] = () => callbacks.onEmailNotice(row);
          }

          return `
            <div class="grid-actions-dual">
              <button type="button" class="btn-grid-act btn-notice-pdf" onclick="window.__gstradar_actions['pdf_${row.id}']()" title="Download / Print Statutory Notice PDF">
                <i class="ph-bold ph-file-pdf"></i>
                <span>Notice PDF</span>
              </button>
              <button type="button" class="btn-grid-act btn-notice-email" onclick="window.__gstradar_actions['email_${row.id}']()" title="Email Statutory Defect Notice">
                <i class="ph-bold ph-envelope-simple"></i>
                <span>Email</span>
              </button>
            </div>
          `;
        }
      }
    ];
  }

  /**
   * Computes statutory summary metrics for the given set of invoices.
   */
  public static computeSummary(invoices: InvoiceDefectRecord[], client: TaxpayerClientInfo) {
    const totalItc = invoices.reduce((sum, i) => sum + (i.booksTax || 0), 0);
    const blockedItc = invoices.reduce((sum, i) => sum + (i.blockedItc || 0), 0);
    const eligibleItc = Math.max(0, totalItc - blockedItc);
    const complianceRate = totalItc > 0 ? ((eligibleItc / totalItc) * 100).toFixed(1) + '%' : '100.0%';

    return {
      clientTitle: `${client.tradeName} (${client.gstin})`,
      auditPeriod: 'September 2026',
      generatedDate: '2026-10-04 | DPDP Act Certified',
      totalItcAudited: `₹${totalItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
      totalBlockedItc: `₹${blockedItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
      eligibleItc: `₹${eligibleItc.toLocaleString('en-IN', { minimumFractionDigits: 2 })}`,
      complianceRate
    };
  }
}
