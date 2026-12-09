---

## Step 1.19 — Install and Configure .NET 10

Install the ASP.NET Core 10 Runtime and its required dependencies.

```bash
sudo apt update && sudo apt install aspnetcore-runtime-10.0
```

The ASP.NET Core Runtime includes the required .NET Runtime. The .NET SDK is not installed because the application will be built and published outside the production server.

Installed versions:

- ASP.NET Core Runtime: 10.0.15
- .NET Runtime: 10.0.15

---

## Step 1.20 — Install and Configure Nginx

Nginx serves as the public-facing web server and reverse proxy for the MealCraft application.

### Install Nginx

```bash
sudo apt install nginx
```

### Enable Automatic Startup

```bash
sudo systemctl enable --now nginx
```

Nginx is configured to start automatically when the server boots.

Installed version: Nginx 1.24.0 (Ubuntu).

The application-specific reverse proxy configuration will be completed during application deployment.

---

## Step 1.21 — Configure Persistent Application Storage

Create a dedicated service account and separate directories for application files, persistent data, encryption keys, backups, and production configuration.

### Create MealCraft Service Account

```bash
sudo useradd --system --user-group --no-create-home --home-dir /var/lib/mealcraft --shell /usr/sbin/nologin mealcraft
```

The account is a restricted system service account that cannot log in interactively.

### Create Directories and Assign Permissions

```bash
sudo install -d -o root -g mealcraft -m 750 /opt/mealcraft

sudo install -d -o mealcraft -g mealcraft -m 750 /var/lib/mealcraft

sudo install -d -o mealcraft -g mealcraft -m 700 /var/lib/mealcraft/data /var/lib/mealcraft/keys

sudo install -d -o root -g root -m 700 /var/backups/mealcraft

sudo install -d -o root -g root -m 700 /etc/mealcraft
```

### Directory Structure

| Directory | Purpose |
|---|---|
| `/opt/mealcraft` | Published application files |
| `/var/lib/mealcraft` | Persistent application storage |
| `/var/lib/mealcraft/data` | SQLite database |
| `/var/lib/mealcraft/keys` | ASP.NET Core Data Protection keys |
| `/var/backups/mealcraft` | Database backups |
| `/etc/mealcraft` | Production configuration and secrets |

### Directory Ownership and Permissions

| Directory | Owner | Group | Permissions |
|---|---|---|---|
| `/opt/mealcraft` | root | mealcraft | 750 |
| `/var/lib/mealcraft` | mealcraft | mealcraft | 750 |
| `/var/lib/mealcraft/data` | mealcraft | mealcraft | 700 |
| `/var/lib/mealcraft/keys` | mealcraft | mealcraft | 700 |
| `/var/backups/mealcraft` | root | root | 700 |
| `/etc/mealcraft` | root | root | 700 |

Persistent data is stored separately from application files so future deployments do not overwrite the database or Data Protection keys.

---

## Step 1.22 — Configure SQLite Database Storage and Backups

### Install SQLite Command-Line Utility

```bash
sudo apt install sqlite3
```

The SQLite command-line utility provides database administration and backup functionality. SQLite does not require a separate database server or continuously running database service.

Installed version: SQLite 3.45.1 (64-bit).

### Establish Database Storage Location

Proposed production database:

```text
/var/lib/mealcraft/data/mealcraft.db
```

Database backup directory:

```text
/var/backups/mealcraft/
```

### Establish Database Backup Policy

| Setting | Proposed Configuration |
|---|---|
| Backup frequency | Once daily |
| Backup time | 2:00 AM Pacific |
| Retention period | 14 days |
| Backup method | SQLite `.backup` command |
| Scheduling mechanism | Systemd timer |
| Backup access | Root only |

The SQLite `.backup` command will be used instead of directly copying the active database file to ensure consistent database backups.

The backup script and automated scheduling will be configured after the production database has been created.

Local backups reside on the existing persistent OS disk and do not protect against complete disk loss.

---

## Step 1.23 — Configure DNS and HTTPS

Configure a free Azure-provided DNS name and a free Let's Encrypt HTTPS certificate for the MealCraft production server.

### Configure Azure Public IP DNS Name

In the Azure Portal:

1. Open the `mealcraft-production-rg` resource group.
2. Select `mealcraft-production-vm-ip`.
3. Under Settings, select Configuration.
4. Set the DNS name label to `mealcraft-production`.
5. Leave all other settings unchanged.
6. Click Save.

#### DNS Configuration

| Setting | Value |
|---|---|
| Public IP resource | mealcraft-production-vm-ip |
| Public IP address | 20.69.127.75 |
| IP assignment | Static |
| DNS name label | mealcraft-production |
| Region | West US 2 |
| DNS hostname | mealcraft-production.westus2.cloudapp.azure.com |

No separate Azure DNS Zone or purchased domain is required.

### Configure Azure Network Security Group (NSG)

In the Azure Portal:

1. Open the `mealcraft-production-rg` resource group.
2. Select `mealcraft-production-nsg`.
3. Under Settings, select Inbound security rules.
4. Click Add.
5. Create the HTTP and HTTPS inbound security rules.

#### HTTP and HTTPS Security Rules

| Setting | HTTP Rule | HTTPS Rule |
|---|---|---|
| Source | Any | Any |
| Source port ranges | * | * |
| Destination | Any | Any |
| Service | Custom | Custom |
| Destination port ranges | 80 | 443 |
| Protocol | TCP | TCP |
| Action | Allow | Allow |
| Priority | 1020 | 1030 |
| Name | Allow-HTTP | Allow-HTTPS |
| Description | Allow public HTTP traffic | Allow public HTTPS traffic |

Preserve the existing restricted SSH security rule and all default Azure security rules.

### Configure Ubuntu Firewall (UFW)

Allow public HTTP and HTTPS traffic through the Ubuntu firewall.

```bash
sudo ufw allow 80/tcp comment 'Public HTTP access'
sudo ufw allow 443/tcp comment 'Public HTTPS access'
```

The existing restricted SSH rule remains unchanged.

#### Public Inbound Port Configuration

| Port | Protocol | Purpose | Access |
|---|---|---|---|
| 22 | TCP | SSH | Authorized IP only |
| 80 | TCP | HTTP | Public |
| 443 | TCP | HTTPS | Public |
| 5000 | TCP | Proposed Kestrel port | Not publicly allowed |

### Create Temporary Nginx Website Configuration

Create a temporary maintenance page until the MealCraft application is deployed.

```bash
sudo nano /etc/nginx/sites-available/mealcraft
```

Add the following configuration:

```nginx
# MealCraft Production Server

server {
    listen 80;
    listen [::]:80;

    server_name mealcraft-production.westus2.cloudapp.azure.com;

    location / {
        default_type text/plain;
        return 200 "MealCraft production server is being configured.";
    }
}
```

Save with `Ctrl + O`, press `Enter`, and exit with `Ctrl + X`.

### Enable MealCraft Website Configuration

Create a symbolic link to enable the MealCraft website.

```bash
sudo ln -s /etc/nginx/sites-available/mealcraft /etc/nginx/sites-enabled/mealcraft
```

Disable the default Nginx website without deleting its original configuration.

```bash
sudo unlink /etc/nginx/sites-enabled/default
```

Validate and apply the Nginx configuration.

```bash
sudo nginx -t && sudo systemctl reload nginx
```

Do not reload Nginx if the configuration syntax test fails.

### Install Certbot

Install Certbot and its Nginx integration package.

```bash
sudo apt install certbot python3-certbot-nginx
```

Installed version: Certbot 2.9.0.

Certbot obtains, installs, and automatically renews Let's Encrypt HTTPS certificates.

### Back Up Nginx Configuration

Preserve the original MealCraft Nginx configuration before Certbot modifies it.

```bash
sudo cp -a --update=none /etc/nginx/sites-available/mealcraft /etc/nginx/sites-available/mealcraft.pre-https.bak
```

### Obtain and Install HTTPS Certificate

```bash
sudo certbot --nginx -d mealcraft-production.westus2.cloudapp.azure.com --redirect
```

When prompted:

1. Enter the administrative email address.
2. Accept the Let's Encrypt Terms of Service by entering `Y`.
3. Decline sharing the email address with the Electronic Frontier Foundation by entering `N`.

Certbot automatically:

- Validates control of the DNS hostname.
- Obtains a trusted HTTPS certificate.
- Stores the certificate and private key.
- Configures Nginx to use HTTPS.
- Configures automatic HTTP-to-HTTPS redirection.
- Configures scheduled certificate renewal.

### HTTPS Certificate Configuration

| Setting | Value |
|---|---|
| Certificate provider | Let's Encrypt |
| Certificate type | ECDSA |
| Initial issuance date | December 3, 2026 |
| Initial expiration date | March 3, 2027 |
| Certificate cost | $0.00 |
| Automatic renewal | Enabled |
| HTTP-to-HTTPS redirection | Enabled |

Certificate location:

```text
/etc/letsencrypt/live/mealcraft-production.westus2.cloudapp.azure.com/fullchain.pem
```

Private key location:

```text
/etc/letsencrypt/live/mealcraft-production.westus2.cloudapp.azure.com/privkey.pem
```

### Test Automatic Certificate Renewal

```bash
sudo certbot renew --dry-run
```

The simulated renewal completed successfully.

The Certbot systemd timer is active and enabled. Manual certificate renewal should not be necessary under normal operating conditions.

Port 80 remains open for HTTP-to-HTTPS redirection and certificate renewal validation.

### Production Website

```text
https://mealcraft-production.westus2.cloudapp.azure.com
```

The production website is publicly accessible over HTTPS and displays a temporary maintenance page until the MealCraft application is deployed.

---

## Setup Status

Steps 1.12–1.23 completed, including the initial configuration of application storage and SQLite.

Completed server infrastructure:

- Azure virtual machine and networking
- Restricted SSH access
- Ubuntu security updates
- Ubuntu firewall configuration
- SSH security hardening
- Persistent swap storage
- ASP.NET Core 10 Runtime
- Nginx web server
- Dedicated MealCraft service account
- Persistent application storage directories
- SQLite command-line utility
- Azure DNS hostname
- Let's Encrypt HTTPS certificate
- Automatic HTTP-to-HTTPS redirection
- Automatic HTTPS certificate renewal

Remaining configuration:

- MealCraft application deployment
- Production environment variables
- Systemd application service
- Production database initialization
- ASP.NET Core Data Protection configuration
- Nginx application reverse proxy
- Automated database backups
- Production email configuration
- Automated GitHub deployment
- Production application testing

Azure billing and free-service eligibility still require follow-up. The VM is not confirmed cost-free.

Production workload performance has not yet been measured.

Next step: Step 1.24 — Deploy MealCraft and Configure the Systemd Application Service.