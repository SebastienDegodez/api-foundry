import type { MigrationGuidesReview, PublishedMigrationGuides } from '../../shared/kernel/foundry';

// What the migration guides of an API ask of Foundry, and nothing more: app/ hands it the HTTP adapter.
export interface MigrationGuidesGateway {
  // The review of the owner team the person belongs to: its team, none when they belong to none, and each guide.
  migrationGuideReview(name: string): Promise<MigrationGuidesReview>;
  // The acceptance of a guide with its explanation corrected, and its rejection: each answers the review as it now is.
  acceptMigrationGuide(name: string, guide: string, explanation: string): Promise<MigrationGuidesReview>;
  rejectMigrationGuide(name: string, guide: string): Promise<MigrationGuidesReview>;
  // The guides published, for everyone.
  publishedMigrationGuides(name: string): Promise<PublishedMigrationGuides>;
}
