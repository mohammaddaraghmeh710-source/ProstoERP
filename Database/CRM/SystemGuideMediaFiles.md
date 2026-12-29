# Work Guide attachment storage

New attachments added through the attachment uploader are stored in `FileManager/SystemGuides`. SQL Server stores their relative paths. The media endpoints enforce access and serve video ranges. Existing records still open from `App_Data/SystemGuideMedia` or their SQL payload.

Apply `053_CRM_SystemGuideFileManager.sql` after the guide migrations. The older migration and move utility below remain available for installations with SQL payloads.

1. Back up the database and the portal's attachment directory. Preserve the directory across deployments and give the IIS application identity read and write access. All portal instances serving the same database must use the same attachment directory contents.
2. Apply migration `050_CRM_SystemGuideMediaFiles.sql` through `Apply-CRM.ps1 -SystemGuidesOnly`. Deploy the updated portal before enabling file-backed uploads or migrating data. For rolling deployments, pause attachment writes until all instances run the updated portal.
3. On the portal server, run `Move-SystemGuideMedia.ps1 -PortalRoot <deployed portal root>`. The script streams each legacy payload to disk, flushes it, verifies its size and commits its file key and payload removal together. Rerunning skips committed rows.
4. Confirm there are no remaining rows with `StorageKey IS NULL`. Open an existing image and seek in an existing video as both a customer and an employee. Upload and read a new attachment.

Back up the database and media directory together. Keep the media directory when restoring or upgrading the portal. Failed transactions and attachment deletions can leave unreferenced files on disk. Reconcile files against the database during maintenance, with uploads and migration stopped.
