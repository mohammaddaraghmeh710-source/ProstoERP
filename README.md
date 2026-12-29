# ProstoERP

## Start on another Windows development machine

1. Install Visual Studio with ASP.NET and web development, IIS Express, .NET Framework 4.7.2 and 4.8 targeting packs, and a compatible SQL Server instance.
2. Restore the separately supplied SQL Server backup (.bak). Give the Windows account running IIS Express access to the restored database. Do not rerun all scripts under Database on a restored database.
3. In a fresh checkout, run this PowerShell command in the folder containing ERP_Prosto.sln. Substitute the SQL instance and restored database name.

    `./Setup-Local.ps1 -Server '.\SQLEXPRESS' -Database 'Prosto_Live'`

4. Open ERP_Prosto.sln in Visual Studio, restore NuGet packages, then build the solution. Alternatively use Developer PowerShell for Visual Studio:

    ```powershell
    MSBuild.exe ERP_Prosto.sln /t:Restore /p:RestorePackagesConfig=true
    MSBuild.exe ERP_Prosto.sln /t:Build /p:Configuration=Debug
    ```

5. Start both Portal (http://localhost:52219/) and Prosto_ERP_API (http://localhost:3001/) using IIS Express.

## Local configuration

Setup-Local.ps1 uses Windows authentication and generates six ignored files from the matching .example templates. It stops if any of these files exist. On a configured workstation, compare existing files with the templates manually and keep local credentials private.

- Portal/Web.config
- Prosto_ERP_API/Web.config
- Prosto_ERP_API/Authentication/AuthenticationAttribute.cs
- Prosto_ERP_ClassLibrary/app.config
- Prosto_ERP_ClassLibrary/My Project/Settings.settings
- Prosto_ERP_ClassLibrary/My Project/Settings.Designer.vb

The script generates credentials for local portal-to-API calls and a new password-reset key. Existing password reset links may not work with this key. Configure email, Microsoft sign-in and external clients separately if needed. Circular email notifications default to off.

Files stored on disk under Portal/FileManager or Portal/App_Data are separate from the database backup. Their contents are not included in this handoff. Existing media and attachment links may therefore be unavailable. Retain folder protection settings and grant the application write access only where needed. The setup script creates the local HRRequests access guard.

Keep backups, generated local files, build outputs and employee data out of Git. Review module-specific documentation in Database before applying any subsequent migrations.
