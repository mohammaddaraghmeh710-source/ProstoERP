IF @@TRANCOUNT=0 THROW 51605,N'Run through the transactional deployment script.',1;

-- The deployment runner restores the brand-scoped reader in migration 035 first.
DROP PROCEDURE IF EXISTS dbo.SystemGuide_SaveRole, dbo.SystemGuide_Roles,
 dbo.SystemGuide_SaveAccessBatch, dbo.SystemGuide_AccessBatchState,
 dbo.SystemGuide_SaveAccess, dbo.SystemGuide_AccessAdmin;
DROP VIEW IF EXISTS dbo.SystemGuideRoleCatalog;
DROP FUNCTION IF EXISTS dbo.SystemGuide_AccessTargets;
DROP TABLE IF EXISTS dbo.SystemGuideRoleGrants, dbo.SystemGuideRoles,
 dbo.SystemGuideSectionAccess, dbo.SystemGuideItemAccess,
 dbo.SystemGuideCategoryAccess, dbo.SystemGuideAccess;
