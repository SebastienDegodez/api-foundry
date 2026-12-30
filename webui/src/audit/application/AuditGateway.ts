import type { AuditOverview, AuditRules, ContractAudit, CorrectionPreview } from '../../shared/kernel/foundry';

// What the Quality screen asks of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface AuditGateway {
  auditRules(): Promise<AuditRules>;
  // The audits of the team space: read, or run again on every contract Foundry finds (E1.9).
  auditOverview(): Promise<AuditOverview>;
  runAudit(): Promise<AuditOverview>;
  contractAudit(key: string): Promise<ContractAudit>;
  // Where the SARIF report of an audited contract is downloaded.
  sarifUrl(key: string): string;
  // The corrected contract as a pull request to preview, then that pull request opened onto the primary source of the
  // contract, holding the patch the preview showed (its digest).
  contractCorrection(key: string): Promise<CorrectionPreview>;
}
