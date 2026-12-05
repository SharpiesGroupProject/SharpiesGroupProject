# .NET Commands

## Run and Build Commands

### Run Application with Hot Reload

```powershell
dotnet watch
```

### Run Application

```powershell
dotnet run
```

### Build Application

```powershell
dotnet build
```

### Display Current .NET SDK Version

```powershell
dotnet --version
```

### Display Installed .NET SDKs

```powershell
dotnet --list-sdks
```

---

## .NET User Secrets Commands

### Initialize User Secrets
Only necessary if UserSecretsId does not already exist in the
project's .csproj file.

```powershell
dotnet user-secrets init
```

### List User Secrets and Their Values
WARNING: Displays confidential information.

```powershell
dotnet user-secrets list
```

### List User Secrets Without Displaying Values
```powershell
dotnet user-secrets list | ForEach-Object {
    ($_ -split ' = ', 2)[0]
}
```

---

## Demo User Configuration

### Configure Original Demo User Password
Requires PowerShell 7. Enter the original Demo User password
when prompted.

```powershell
$demoPassword = Read-Host "Enter the original Demo User password" -MaskInput
dotnet user-secrets set "DemoUser:Password" "$demoPassword"
Remove-Variable demoPassword
```

### Demo User Login
- Email: demo@mealcraft.local
- Password: Original password configured in User Secrets

---

## Demo User Password Restoration

<span style="color: red; text-underline-offset: 6px;"><u>*For private local Development environments only.*</u></span>

### Restore Original Demo User Password
Stop MealCraft before running this command. Restores the original
password without deleting the account or associated application data.

```powershell
dotnet run -- --restore-demo-password
```

### Verify Password Restoration Exit Code
Run immediately after the password restoration command.

```powershell
$LASTEXITCODE
```

- `0` = Successful
- `1` = Failed or not permitted

### Restart MealCraft
```powershell
dotnet watch
```

### Legacy Password Reset Flag Method
Use the password restoration command above instead of this older
method whenever possible.

Enable temporary password reset:

```powershell
dotnet user-secrets set "DemoUser:ResetPassword" "true"
```

Start MealCraft:

```powershell
dotnet watch
```

Stop MealCraft using `Ctrl + C` and immediately remove the reset flag:

```powershell
dotnet user-secrets remove "DemoUser:ResetPassword"
```

Restart MealCraft:

```powershell
dotnet watch
```

---
## Demo User Username Restoration

Restores the Demo User's original username (`DemoUser`) without
changing its password, registered email address, user ID, or
associated application data.

**Important:** This command is only permitted in a private local
Development environment. Never run it against a shared or production
database.

### Stop MealCraft

Press `Ctrl + C`.

### Restore the Original Username

```powershell
dotnet run -- --restore-demo-username
```

Expected successful response:

```
The Demo User username was successfully restored.
```

If the username is already restored:

```
The Demo User is already using its original username.
```

### Verify the Exit Code

```powershell
$LASTEXITCODE
```

- `0` = Successful
- `1` = Failed or not permitted

### Restart MealCraft

```powershell
dotnet watch
```

### Verify Account Information

- Email: `demo@mealcraft.local`
- Username: `DemoUser`
- Password: Current Demo User password

Navigate to Account Management to verify that the username has
been restored.

**Note:** Username restoration does not restore the original
password. Password restoration must be performed separately
if needed.

---

## Restore the Demo User's Original Username and Password

Use these commands after testing account management functionality
when both the Demo User's username and password have been changed.

Stop MealCraft by pressing `Ctrl + C`.

### Restore the Original Password

```powershell
dotnet run -- --restore-demo-password
```

### Restore the Original Username

```powershell
dotnet run -- --restore-demo-username
```

### Disable the Demo User Email Recipient Override (if enabled)

```powershell
dotnet user-secrets set "DemoUser:AllowPasswordResetEmailOverride" "false"
```

### Restart MealCraft

```powershell
dotnet watch
```

**Important:** Verify that each restoration command completes
successfully before restarting MealCraft.

The Demo User's original login information will now be restored,
provided both restoration commands succeeded. All existing
application data is preserved.

- Email: `demo@mealcraft.local`
- Username: `DemoUser`
- Password: Original password configured in .NET User Secrets

---

## Demo User Password Reset Email Override

Allows password reset emails for demo@mealcraft.local to be sent
to a temporary email address.

For private local Development environments using localhost only.

### Enable Demo User Email Recipient Override
```powershell
dotnet user-secrets set "DemoUser:AllowPasswordResetEmailOverride" "true"
```

### Disable Demo User Email Recipient Override
Disable the override when testing is complete.

```powershell
dotnet user-secrets set "DemoUser:AllowPasswordResetEmailOverride" "false"
```

### Restart MealCraft After Configuration Changes
```powershell
dotnet watch
```

---

## Brevo Email Service Configuration

One-time configuration for each local development environment.

### Configure Brevo API Key
Requires PowerShell 7. Enter your assigned development API key
when prompted.

```powershell
$brevoApiKey = Read-Host "Enter your Brevo API key" -MaskInput
dotnet user-secrets set "Brevo:ApiKey" "$brevoApiKey"
Remove-Variable brevoApiKey
```

### Configure Brevo Sender Name
```powershell
dotnet user-secrets set "Brevo:SenderName" "MealCraft"
```

### Configure Brevo Sender Email Address
```powershell
dotnet user-secrets set "Brevo:SenderEmail" "mealcraftapplication@gmail.com"
```

### Verify Brevo Configuration
Displays configuration keys without exposing their values.

```powershell
dotnet user-secrets list | ForEach-Object {
    ($_ -split ' = ', 2)[0]
}
```

Required configuration keys:

- Brevo:ApiKey
- Brevo:SenderName
- Brevo:SenderEmail

### Restart MealCraft
```powershell
dotnet watch
```

---

## SQLite Database Verification Commands

Run these queries using the SQLite database query editor,
not the PowerShell terminal.

### Verify Demo User Password Hash
```sql
SELECT
    UserName,
    Email,
    PasswordHash
FROM Users
WHERE Email = 'demo@mealcraft.local';
```

### Verify Demo User Password Configuration Status
```sql
SELECT
    UserName,
    Email,
    CASE
        WHEN PasswordHash IS NULL THEN 'No password configured'
        ELSE 'Password configured'
    END AS PasswordStatus
FROM Users
WHERE Email = 'demo@mealcraft.local';
```

---


# Linux (Ubuntu 24.04) Server Commands

## SSH Connection Commands

### Connect to Jeremy's MealCraft Production Server

Run the following command from Windows PowerShell:

```powershell
ssh -o IdentitiesOnly=yes -i "$env:USERPROFILE\.ssh\mealcraft-production-ssh-key.pem" azureuser@20.69.127.75
```

### Disconnect from Server

```bash
exit
```

## File Backup Commands

### Create a Backup Without Overwriting an Existing Backup

Creates a backup while preserving file attributes. If the backup
already exists, it will not be overwritten.

```bash
sudo cp -a --update=none /etc/fstab /etc/fstab.pre-swap.bak
```

- `sudo` — Executes the command with administrative privileges.
- `cp` — Copies the file.
- `-a` — Preserves file permissions, ownership, and timestamps.
- `--update=none` — Prevents overwriting an existing destination file.

**Important:** If the backup already exists, this command preserves the existing backup rather than creating a new one. This is particularly useful when you want to preserve the original configuration before making server changes.

### General Backup Command Syntax

```bash
sudo cp -a --update=none /path/to/original /path/to/backup
```

*Use this command before modifying important server configuration
files to preserve the original configuration.*