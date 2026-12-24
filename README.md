# OSRS Companion

A local website about your own Old School RuneScape account: boss KC, uniques, prices and how lucky you really are.
It only reads public data. It never touches the game client and needs no RuneScape login.

## Set up on Windows

If you copy the project folder from another computer, leave out `.env`, `src/Osrs.Web/appsettings.Local.json` and all `bin`
and `obj` folders. The first two hold that computer's database password and port. Step 3 creates a new one for this PC.

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and PostgreSQL.
2. Create a database. In pgAdmin or `psql`, as the `postgres` user, run these **one at a time**. Together they fail:

   ```sql
   CREATE ROLE osrs LOGIN PASSWORD 'choose-a-password';
   CREATE DATABASE osrs_companion OWNER osrs;
   ```

3. Create `src/Osrs.Web/appsettings.Local.json`. Git ignores this file, so the password stays on your PC.

   ```json
   {
     "ConnectionStrings": {
       "Companion": "Host=localhost;Port=5432;Database=osrs_companion;Username=osrs;Password=choose-a-password"
     }
   }
   ```

4. Start the site and open <http://localhost:5121>. The tables are created on the first start.

   ```
   dotnet run --project src/Osrs.Web
   ```

5. Enter your player name. Then, for each boss, log your past uniques and tick **I've logged all my past uniques**.
   On the Fractured Archive page, also enter your raids per team size and how many purples you've seen in total.

The site can only be opened from the PC it runs on, and it refuses connections from other websites.

## Back up your data

Your drops and raids exist only in the database, so back it up now and then, and always before updating the app. In
PowerShell, with your PostgreSQL version instead of `17`:

```powershell
& "C:\Program Files\PostgreSQL\17\bin\pg_dump.exe" -h localhost -U osrs -F c -f "$HOME\osrs-backup.dump" osrs_companion
```

It asks for the password of the `osrs` role. Copy the file to another drive or the cloud as well. It holds your player name
and everything you logged, but no password.

To restore it, stop the app. As the `postgres` user, set the current database aside and create an empty one. Run these one
at a time too, and use another name if `osrs_companion_old` already exists:

```sql
ALTER DATABASE osrs_companion RENAME TO osrs_companion_old;
CREATE DATABASE osrs_companion OWNER osrs;
```

Then fill it from the backup and start the app:

```powershell
& "C:\Program Files\PostgreSQL\17\bin\pg_restore.exe" -h localhost -U osrs --single-transaction -d osrs_companion "$HOME\osrs-backup.dump"
```

Delete `osrs_companion_old` yourself once everything looks right.

## Database with Docker instead

Create `.env` with `OSRS_DB_PASSWORD=choose-a-password`, run `docker compose up -d`, and use `Port=5433` in
`appsettings.Local.json`.

## External services

| Service | Used for | Sent |
|---|---|---|
| Official hiscores (`secure.runescape.com`) | Levels, XP, KC | Player name |
| OSRS Wiki prices (`prices.runescape.wiki`) | Item prices | Nothing about you |

Both are public and used without a login or key. Each gets one request a day, plus **Sync now**, which has a cooldown.
If a service refuses or asks us to slow down, the app stays away until it is allowed again.

## Development

- Build: `dotnet build`. Test: `dotnet test`.
- `src/Osrs.Core`: probability maths, drop rates and sync rules. No database or web code.
- `src/Osrs.Web`: pages and database. Each feature has its own folder under `Features`.
- **A drop rate changed:** add a `RatePeriod` in `Catalogue.cs`, or a `RaidRatePeriod` in `FracturedArchiveRates.cs`.
- **New boss:** add it to `Catalogue.Bosses`. Its page appears by itself.
- **Database change:** edit `Data/Entities.cs`, then run `dotnet tool restore` and
  `dotnet ef migrations add <Name> --project src/Osrs.Web -o Data/Migrations`.
