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
  public static initialAuditLogs: AuditLogRecord[] = [];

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
