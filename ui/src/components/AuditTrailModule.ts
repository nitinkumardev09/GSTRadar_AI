/**
 * AuditTrailModule.ts
 * Manages statutory audit logs under DPDP Act 2023 and Section 16(2)(aa).
 * Provides event formatting, action badges, and zero cloud egress verification tags.
 */

export interface AuditLogRecord {
  id: string;
  timestamp: string;
  user: string;
  action: string;
  details: string;
  ipAddress?: string;
  complianceTag?: string;
}

export class AuditTrailModule {
  public static initialAuditLogs: AuditLogRecord[] = [
    {
      id: 'log-1',
      timestamp: '2026-10-04 14:32:10 IST',
      user: 'CA Nitin Sharma',
      action: 'RECON_AUDIT_COMPLETED',
      details: 'Automated 1-Click reconciliation executed for Rajesh Trading Co. (07AAAAA0000A1Z5). 2 Discrepancies identified.',
      complianceTag: 'DPDP Act 2023 • Local Terminal Audit'
    },
    {
      id: 'log-2',
      timestamp: '2026-10-04 14:30:45 IST',
      user: 'CA Nitin Sharma',
      action: 'GSTR2B_STATEMENT_INGESTED',
      details: 'GSTR-2B JSON statement parsed locally via sub-second parser. 3 outward records matched.',
      complianceTag: 'Zero Cloud Egress'
    },
    {
      id: 'log-3',
      timestamp: '2026-10-04 14:28:12 IST',
      user: 'CA Nitin Sharma',
      action: 'CA_TERMINAL_LOGIN',
      details: 'Station authenticated with PBKDF2 hash & ICAI FRN 014529N. 7-Day signed JWT provisioned.',
      complianceTag: 'ICAI Security Standard'
    }
  ];

  public static getActionBadge(action: string): { label: string; className: string } {
    if (action.includes('RECON') || action.includes('AUDIT')) {
      return { label: action.replace(/_/g, ' '), className: 'chip-emerald' };
    }
    if (action.includes('DISPATCH') || action.includes('NOTICE')) {
      return { label: action.replace(/_/g, ' '), className: 'chip-amber' };
    }
    return { label: action.replace(/_/g, ' '), className: 'chip-primary' };
  }
}
