# OSRS
- C# / .NET project. Tests use xUnit and Moq.
- Build: `dotnet build`. Test: `dotnet test`.
- For code changes, use the work-loop skill.
- Past changes are logged in docs/session-logs/. Search there for the files you're about to change. If a log and the code disagree, trust the code.
- `src/Osrs.Core` holds the maths, drop rates and sync rules; `src/Osrs.Web` holds the Blazor pages and database, one folder per feature under `Features`.
- Run: see docs/setup.md. The database password lives in `src/Osrs.Web/appsettings.Local.json`, which git ignores.
- External APIs: only through `SyncService`, which enforces cooldowns. Never use an API that needs a login.
- Drop rates are dated. Add a new period when Jagex changes one; don't edit old periods.
