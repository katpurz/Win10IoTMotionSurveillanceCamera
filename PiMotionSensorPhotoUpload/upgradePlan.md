# Upgrade Plan: Win10IoTMotionSurveillanceCamera to .NET 9.0

This document outlines the steps and checklist to modernize and upgrade the solution from .NET Core 5.0 / .NET Framework 4.8 to .NET 9.0, following best practices for maintainability, security, and performance.

---

## 1. Preparation

- [ ] **Backup the Solution**
  - Ensure the current codebase is committed and pushed to a remote repository.
  - Create a separate branch for the upgrade (e.g., `upgrade/dotnet9`).

- [ ] **Review Current State**
  - Inventory all projects, dependencies, and target frameworks.
  - Document any platform-specific code (e.g., UWP, IoT, Azure).

---

## 2. Assess Compatibility

- [ ] **Check Project Types**
  - Identify UWP, ASP.NET MVC, and class library projects.
  - Note: UWP is not directly supported in .NET 9.0; consider migration to WinUI 3 or MAUI for client apps.

- [ ] **List Dependencies**
  - List all NuGet packages and their versions.
  - Check for .NET 9.0 compatibility or available updates.

- [ ] **Identify Deprecated APIs**
  - Search for APIs deprecated or removed in .NET 6+ (e.g., certain UWP, WCF, or legacy ASP.NET APIs).

---

## 3. Upgrade Steps

- [ ] **Update Project Files**
  - Convert `.csproj` files to SDK-style if not already.
  - Change `<TargetFramework>` to `net9.0` (or `net9.0-windows` for Windows-specific features).

- [ ] **Update Dependencies**
  - Upgrade all NuGet packages to the latest compatible versions.
  - Replace or remove unsupported packages.

- [ ] **Migrate UWP Projects**
  - If using UWP, plan migration to WinUI 3 (Windows App SDK) or .NET MAUI.
  - Update project references and code as needed.

- [ ] **Update Azure SDK Usage**
  - Ensure Azure SDKs are up-to-date and compatible with .NET 9.0.

- [ ] **Refactor Code**
  - Replace deprecated APIs and patterns.
  - Adopt modern C# features and best practices (nullable reference types, async/await, etc.).

---

## 4. Testing

- [ ] **Build and Resolve Errors**
  - Build the solution and resolve all compilation errors and warnings.

- [ ] **Run Unit and Integration Tests**
  - Update or add tests as needed.
  - Ensure all tests pass.

- [ ] **Manual Testing**
  - Test all major features on supported platforms/devices (e.g., Raspberry Pi, Azure, web).

---

## 5. Deployment

- [ ] **Update Deployment Scripts**
  - Update CI/CD pipelines for .NET 9.0.
  - Update deployment documentation.

- [ ] **Deploy to Test Environment**
  - Deploy to a staging/test device and verify functionality.

- [ ] **Monitor and Validate**
  - Monitor logs and performance.
  - Validate cloud integration (Azure Blob Storage, etc.).

---

## 6. Documentation & Finalization

- [ ] **Update Documentation**
  - Update README, usage guides, and developer notes for .NET 9.0.

- [ ] **Merge and Tag**
  - Merge the upgrade branch to main after successful testing.
  - Tag the release (e.g., `v2.0-dotnet9`).

---

## Notes

- UWP is not supported in .NET 9.0. Migration to WinUI 3 or .NET MAUI is required for client-side apps.
- Some APIs and libraries may not yet support .NET 9.0; check vendor roadmaps and GitHub issues for updates.
- Consider adopting modern DevOps practices (CI/CD, code analysis, etc.) as part of the upgrade.

---

**References:**
- [.NET Upgrade Assistant](https://learn.microsoft.com/en-us/dotnet/core/porting/upgrade-assistant-overview)
- [Migrate from UWP to WinUI 3](https://learn.microsoft.com/en-us/windows/apps/winui/winui3/migrate-to-winui3)
- [Azure SDK for .NET](https://azure.github.io/azure-sdk/releases/latest/dotnet.html)