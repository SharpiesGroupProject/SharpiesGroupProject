# Steps to Deploy MealCraft Code

Personal Azure Linux VM --- initial deployment completed December 3, 2026.

## Scope and prerequisites (Steps 1.24A--B)

This is the companion to `MealCraft Production Server Setup.md` and the subsequent server setup instructions (Steps 1.19--1.23). It starts after the VM, SSH, firewall, swap, ASP.NET Core 10 runtime, Nginx, SQLite, service account, storage directories, DNS and HTTPS certificate have been configured. Those infrastructure setup procedures are not repeated here.

-   Local terminal: VS Code integrated Windows PowerShell, in the MealCraft directory containing `MealCraft.csproj`.
-   Remote terminal: Ubuntu Bash over SSH, logged in as `azureuser`.
-   VM: `mealcraft-production-vm`, Linux x64, public IP `20.69.127.75`.
-   Public URL: https://mealcraft-production.westus2.cloudapp.azure.com/
-   Application files: `/opt/mealcraft`; database: `/var/lib/mealcraft/data/mealcraft.db`; Data Protection keys: `/var/lib/mealcraft/keys`.
-   Application service: `mealcraft.service`; service account: `mealcraft`.

This deployment uses the current local source code, including uncommitted changes. It does not push or merge to GitHub or trigger Tristan's separate deployment. The instructions below are for the first installation, not an in-place upgrade of a live installation.

## Step 1.24C --- Prepare the application code

### Update Program.cs

Add these using statements:

``` csharp
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
```

Immediately after `var builder = WebApplication.CreateBuilder(args);`, add:

``` csharp
// Configure forwarded headers when running behind
// the MealCraft production reverse proxy.
var useForwardedHeaders = builder.Configuration
    .GetValue<bool>("ReverseProxy:Enabled");

if (useForwardedHeaders)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto;

        options.ForwardLimit = 1;
    });
}
```

Retain the default trusted loopback proxy restrictions. Do not clear the trusted proxy lists. Nginx connects through `127.0.0.1`.

Keep the existing SQLite connection string and directory creation logic. Update its explanatory comment to identify both production paths:

``` csharp
// Factory (also registers a scoped context) so Blazor
// Server components get short-lived contexts.
//
// Configure SQLite using an environment-specific connection string.
// Store the production database outside the published application directory.
//
// Azure App Service:
// Data Source=/home/data/mealcraft.db
//
// Personal Azure Linux VM:
// Data Source=/var/lib/mealcraft/data/mealcraft.db
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Data Source=mealcraft.db";
```

After `builder.Services.AddAuthorization();` and `builder.Services.AddCascadingAuthenticationState();`, add:

``` csharp
// Configure persistent ASP.NET Core Data Protection keys
// when a storage location is provided.
var dataProtectionKeyPath = builder.Configuration[
    "DataProtection:KeyPath"];

if (!string.IsNullOrWhiteSpace(dataProtectionKeyPath))
{
    Directory.CreateDirectory(dataProtectionKeyPath);

    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new DirectoryInfo(dataProtectionKeyPath))
        .SetApplicationName("MealCraft");
}
```

At the beginning of the HTTP request pipeline, before the production exception handler, HSTS, HTTPS redirection and authentication, add:

``` csharp
// Process forwarded headers before HTTPS redirection,
// authentication, and other request processing.
if (useForwardedHeaders)
{
    app.UseForwardedHeaders();
}
```

These settings are conditional so that environments without the new configuration retain their existing behavior. Preserve the remaining authentication, static assets, password reset and logout configuration. No changes to `appsettings.json` or `MealCraft.csproj` were required.

### Review Data/DbSeeder.cs

No changes were required. Confirm that migrations execute before the development-only early return and demo password validation:

``` csharp
if (context.Database.IsRelational())
{
    await context.Database.MigrateAsync(cancellationToken);
}

if (!seedDemoData)
{
    return;
}
```

In `Program.cs`, retain the existing call:

``` csharp
await DbSeeder.SeedAsync(dbContext, userManager, demoPassword,
    seedDemoData: app.Environment.IsDevelopment());
```

Production creates the database and applies migrations without creating DemoUser or demo data. The demo password restoration command remains Development-only. Do not transfer the development database.

### Test locally

**Local PowerShell:**

``` powershell
dotnet watch
```

Confirm compilation, startup, login, existing user data and logout. Stop with `Ctrl + C` before publishing.

## Step 1.24D --- Publish MealCraft for Linux

**Local PowerShell**, in the project directory:

``` powershell
dotnet publish -c Release -r linux-x64 --self-contained false -o "$env:TEMP\MealCraft-Publish"
```

Release produces optimized deployment files; `linux-x64` targets the VM; framework-dependent publishing uses the installed server runtime. Use a fresh output directory if publishing again to avoid stale files.

``` powershell
Get-ChildItem "$env:TEMP\MealCraft-Publish"
Get-ChildItem "$env:TEMP\MealCraft-Publish" -Recurse -File -Include *.db,*.db-wal,*.db-shm,*.sqlite,*.sqlite3
```

Confirm `MealCraft.dll`, runtime configuration, dependencies, `libe_sqlite3.so` and `wwwroot` exist. The database search should return nothing. Review published configuration for secrets before transfer.

## Step 1.24E --- Transfer published files

**Local PowerShell:**

``` powershell
Remove-Item "$env:TEMP\MealCraft-Publish\appsettings.Development.json"
tar -czf "$env:TEMP\MealCraft-Publish.tar.gz" -C "$env:TEMP\MealCraft-Publish" .
Get-Item "$env:TEMP\MealCraft-Publish.tar.gz" | Select-Object Name, Length
scp -o IdentitiesOnly=yes -i "$env:USERPROFILE\.ssh\mealcraft-production-ssh-key.pem" "$env:TEMP\MealCraft-Publish.tar.gz" azureuser@20.69.127.75:/home/azureuser/
```

Remove only the published development configuration, not the source file. `tar -czf` creates a gzip archive; `-C` selects the source directory. SCP transfers the archive over SSH using the specified private key.

**Remote Bash:**

``` bash
ls -lh /home/azureuser/MealCraft-Publish.tar.gz
stat -c '%s' /home/azureuser/MealCraft-Publish.tar.gz
```

Compare the exact byte count to the local archive (original deployment: 7,682,836 bytes). These checks are read-only.

## Step 1.24F --- Install application files and configure permissions

**Remote Bash:**

``` bash
sudo ls -la /opt/mealcraft
```

For the initial installation the directory must be empty. Stop if existing application files are present.

``` bash
sudo tar -xzf /home/azureuser/MealCraft-Publish.tar.gz -C /opt/mealcraft --no-same-owner --no-same-permissions
sudo chown -R root:mealcraft /opt/mealcraft
sudo find /opt/mealcraft -type d -exec chmod 750 {} +
sudo find /opt/mealcraft -type f -exec chmod 640 {} +
```

Extract the archive without restoring its original ownership or exact permissions. Recursively assign root ownership and MealCraft group access. Directories are traversable and files readable by the service account, but neither is writable by it. `find -exec ... {} +` applies permissions in batches.

``` bash
sudo -u mealcraft test -r /opt/mealcraft/MealCraft.dll && echo "PASS: Application is readable"
sudo -u mealcraft test ! -w /opt/mealcraft && echo "PASS: Application directory is not writable"
sudo -u mealcraft test ! -w /opt/mealcraft/MealCraft.dll && echo "PASS: Application file is not writable"
```

All three read-only checks should pass. Do not run the DLL directly as `azureuser`: permission denied is expected. Do not install an SDK or loosen permissions to fix that error. Systemd will launch the DLL under the correct service account.

## Step 1.24G --- Configure production environment variables

**Remote Bash --- initial setup only:**

``` bash
sudo install -o root -g root -m 600 /dev/null /etc/mealcraft/mealcraft.env
sudo nano /etc/mealcraft/mealcraft.env
```

The install command creates an empty root-only file; it overwrites existing contents, so never repeat it on an existing configuration. Enter:

``` ini
# MealCraft Personal Production Environment

# ASP.NET Core Configuration
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5000

# Database Configuration
ConnectionStrings__Default="Data Source=/var/lib/mealcraft/data/mealcraft.db"

# Reverse Proxy Configuration
ReverseProxy__Enabled=true
AllowedHosts=mealcraft-production.westus2.cloudapp.azure.com

# Data Protection Configuration
DataProtection__KeyPath=/var/lib/mealcraft/keys

# Application Configuration
Application__BaseUrl=https://mealcraft-production.westus2.cloudapp.azure.com

# Demo User Security
DemoUser__AllowPasswordResetEmailOverride=false
```

For all nano edits, save with `Ctrl + O`, press `Enter`, then exit with `Ctrl + X`.

``` bash
sudo ls -ld /etc/mealcraft
sudo ls -l /etc/mealcraft/mealcraft.env
```

Expect root:root ownership, directory mode 700 and file mode 600. Systemd loads the file before launching the restricted service account. The settings select Production, bind Kestrel to loopback, preserve database and keys, and enable proxy handling. Brevo settings are deferred to Step 1.25. Do not commit production secrets.

## Step 1.24H --- Create systemd application service

**Remote Bash:**

``` bash
sudo nano /etc/systemd/system/mealcraft.service
```

Enter:

``` ini
# MealCraft Personal Production Service

[Unit]
Description=MealCraft Production Application
After=network.target

[Service]
Type=simple
User=mealcraft
Group=mealcraft
WorkingDirectory=/opt/mealcraft
ExecStart=/usr/bin/dotnet /opt/mealcraft/MealCraft.dll
EnvironmentFile=/etc/mealcraft/mealcraft.env
Restart=on-failure
RestartSec=10
UMask=0077
NoNewPrivileges=true
PrivateTmp=true
SyslogIdentifier=mealcraft

[Install]
WantedBy=multi-user.target
```

The service runs independently of SSH, restarts after failures with a ten-second delay, and restricts new file permissions and privilege escalation. `PrivateTmp` isolates temporary storage.

``` bash
sudo systemd-analyze verify /etc/systemd/system/mealcraft.service
```

If validation succeeds, reload systemd and enable automatic startup:

``` bash
sudo systemctl daemon-reload
sudo systemctl enable mealcraft.service
systemctl is-enabled mealcraft.service
systemctl is-active mealcraft.service
```

Expected: `enabled`, `inactive`. Enabling does not start the application immediately.

## Step 1.24I --- Start MealCraft and initialize production database

**Remote Bash:**

``` bash
sudo systemctl start mealcraft.service
sudo systemctl status mealcraft.service --no-pager
sudo journalctl -u mealcraft.service -n 60 --no-pager
```

The start command launches the service and initializes persistent storage. Status and journal commands are read-only. Expect `active (running)`, Production environment, `/opt/mealcraft` content root and listening on `http://127.0.0.1:5000`. Stop and investigate if startup fails.

``` bash
sudo ls -lh /var/lib/mealcraft/data
sudo ls -lh /var/lib/mealcraft/keys
sudo -u mealcraft sqlite3 -readonly /var/lib/mealcraft/data/mealcraft.db "SELECT MigrationId FROM __EFMigrationsHistory;"
sudo -u mealcraft sqlite3 -readonly /var/lib/mealcraft/data/mealcraft.db "SELECT COUNT(*) FROM Users;"
```

Expect database and key files owned by mealcraft:mealcraft, mode 600. WAL and SHM files may be present. Eight migrations applied in the initial deployment. User count should be zero before first registration. MealCraft uses `Users`, not `AspNetUsers`.

The Data Protection XML encryption warning is expected with this configuration: the key files are access-restricted but not encrypted by ASP.NET Core itself.

### Verify internal connectivity

``` bash
sudo ss -ltnp 'sport = :5000'
curl -sS -D - -o /dev/null --max-time 15 \
  -H 'Host: mealcraft-production.westus2.cloudapp.azure.com' \
  -H 'X-Forwarded-Proto: https' \
  http://127.0.0.1:5000/
```

`ss` verifies the loopback listener. Curl sends a GET request with the permitted host and simulated HTTPS proxy header, displays headers and discards the body. Expect HTTP 200 or an appropriate redirect. Do not use `curl -I` for Blazor endpoints that reject HEAD with HTTP 405. Do not share cookie values from response headers.

## Step 1.24J --- Configure Nginx reverse proxy

**Remote Bash:**

``` bash
sudo cp -a --update=none /etc/nginx/sites-available/mealcraft /etc/nginx/sites-available/mealcraft.pre-proxy.bak
sudo nano /etc/nginx/conf.d/mealcraft-websocket.conf
```

The copy preserves the existing HTTPS maintenance configuration without overwriting an earlier backup. Enter the WebSocket map:

``` nginx
# MealCraft WebSocket Connection Support
map $http_upgrade $mealcraft_connection_upgrade {
    default upgrade;
    '' close;
}
```

``` bash
sudo nano /etc/nginx/sites-available/mealcraft
```

Replace only the maintenance `location /` block with:

``` nginx
location / {
    proxy_pass http://127.0.0.1:5000;
    proxy_http_version 1.1;

    # Forward original request information
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $remote_addr;
    proxy_set_header X-Forwarded-Proto $scheme;

    # Support Blazor SignalR and WebSockets
    proxy_set_header Upgrade $http_upgrade;
    proxy_set_header Connection $mealcraft_connection_upgrade;

    # Support persistent interactive connections
    proxy_read_timeout 120s;
    proxy_send_timeout 120s;
    proxy_buffering off;
}
```

Preserve all Certbot certificate settings and HTTP-to-HTTPS redirection. The proxy forwards requests and supports persistent Blazor connections while Kestrel remains private.

``` bash
sudo nginx -t && sudo systemctl reload nginx
curl -sS -o /dev/null -w 'HTTP status: %{http_code}\n' --max-time 15 https://mealcraft-production.westus2.cloudapp.azure.com/
```

Reload occurs only if validation succeeds. Expect HTTP 200. Open the public URL in the local browser and confirm MealCraft replaces the maintenance page.

## Step 1.24K --- Verify public application functionality

### Browser tests

-   Verify HTTPS, registration, login, logout, and protected page access before and after authentication.
-   Create products and recipes with ingredients; edit and save recipes.
-   Assign recipes to the meal planner, navigate weeks, generate/update grocery list and mark items purchased.
-   Refresh and verify data persists. Check styling, images, icons, interactive controls and mobile layout.

### Verify WebSocket connectivity

Open an interactive page such as Weekly Meal Planner. Press F12, select Network, choose **Socket** (called WS in some browsers) or enter `resource-type:websocket` in the filter field. Refresh. Expect `_blazor` connection with status 101, type websocket. Pending is normal for an open connection.

### Verify persistence after restart

While logged in with saved test data, run in **remote Bash**:

``` bash
sudo systemctl restart mealcraft.service
systemctl is-active mealcraft.service
```

Restart briefly interrupts the application; expect `active`. Refresh the browser and verify HTTPS access, existing login session, account, products, recipes, meal plans, grocery items and purchased status survive.

### Verify logs and resource usage

``` bash
sudo journalctl -u mealcraft.service -p warning -n 30 --no-pager
sudo -u mealcraft sqlite3 -readonly /var/lib/mealcraft/data/mealcraft.db "SELECT COUNT(*) FROM Users;"
free -h
df -h /
```

These read-only commands check warnings/errors, user count, RAM/swap and available disk space. Initial results: no entries in the filtered journal query, one registered user, 495 MiB available RAM, 22 MiB swap used and 57 GiB available disk space. These are observations, not capacity guarantees.

## Deployment status

Steps 1.24A--K completed. All 20 browser functionality checks and all eight persistence checks passed; WebSocket status 101 confirmed. MealCraft is publicly operational. No multi-user load test or post-deployment VM reboot was performed in this stage.

Next: Step 1.24L --- automated database backups. Production email (1.25), automated GitHub deployment (1.26), final production testing (1.27), and Azure billing verification remain outstanding. This document intentionally excludes those unfinished procedures.

For subsequent deployments, retain the environment file, database and Data Protection keys. Do not repeat initial-install commands blindly: plan a verified database backup, controlled service stop, application-file replacement, restart and rollback procedure before updating the live instance.
