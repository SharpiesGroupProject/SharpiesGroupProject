# MealCraft Production Server Setup

Azure personal production environment --- Ubuntu 24.04 LTS.

This document records the setup through Step 1.18. Run PowerShell commands locally on Windows and Bash commands inside the remote SSH session unless otherwise specified.

------------------------------------------------------------------------

## Step 1.12 --- Create Azure Virtual Machine

Create a virtual machine in the Azure Portal using the following configuration:

  --------------------------------------------------------------------------------------------
  Setting                              Value
  ------------------------------------ -------------------------------------------------------
  Subscription                         Azure for Students

  Resource group                       mealcraft-production-rg

  Virtual machine                      mealcraft-production-vm

  Region                               West US 2

  Image                                Ubuntu Server 24.04 LTS, x64

  Size                                 Standard_B2ats_v2 (2 vCPUs, 1 GiB RAM)

  Security type                        Trusted Launch

  Secure Boot / vTPM                   Enabled

  Availability redundancy              None

  Authentication                       SSH public key

  Username                             azureuser

  SSH key name                         mealcraft-production-ssh-key

  OS disk                              64 GiB Premium SSD LRS (P6)

  Delete OS disk with VM               No

  Public IP                            Static Standard IPv4

  Public IP name                       mealcraft-production-vm-ip

  Assigned public IP                   20.69.127.75

  Virtual network                      mealcraft-production-vnet (172.16.0.0/16)

  Subnet                               mealcraft-production-subnet (172.16.0.0/24)

  Default outbound access              Disabled; explicit public IP provides outbound access

  Network security group               mealcraft-production-nsg

  Boot diagnostics                     Enabled, managed storage

  Patch orchestration                  Image default

  Periodic assessment                  Enabled

  Auto-shutdown / Spot / Hibernation   Disabled

  Backup / Site Recovery               Not configured
  --------------------------------------------------------------------------------------------

### Configure Azure Network Security Group

Configure the inbound SSH rule before connecting:

  Setting            Value
  ------------------ -------------------
  Name               default-allow-ssh
  Priority           1010
  Source             50.39.205.227/32
  Source port        Any
  Destination        Any
  Destination port   22
  Protocol           TCP
  Action             Allow

Use your current authorized public IP when reproducing this setup. Do not expose SSH to all Internet addresses. Leave HTTP and HTTPS closed until the web server is ready.

### Resource Tags

-   Application: MealCraft
-   Environment: Production
-   Organization: Jeremy's Software
-   Deployment: Personal

Download the generated SSH private key and store it at:

``` text
C:\Users\Owner\.ssh\mealcraft-production-ssh-key.pem
```

Keep the key private. Restrict Windows file permissions to the owner and authorized system administrators. Do not commit it to GitHub.

------------------------------------------------------------------------

## Step 1.13 --- Connect to Production Server

### Connect Using SSH

Run from Windows PowerShell:

``` powershell
ssh -o IdentitiesOnly=yes -i "$env:USERPROFILE\.ssh\mealcraft-production-ssh-key.pem" azureuser@20.69.127.75
```

For a new VM, confirm the SSH host fingerprint through Azure Run Command before accepting it. Use the new VM's assigned IP if recreating the server.

### Disconnect from Server

``` bash
exit
```

------------------------------------------------------------------------

## Steps 1.14--1.15 --- Server Environment and Outbound Connectivity

These steps consisted of environment and connectivity checks only. No additional packages or network resources were configured.

------------------------------------------------------------------------

## Step 1.16 --- Update Ubuntu

### Refresh Package Lists and Install Updates

``` bash
sudo apt update
sudo apt upgrade
```

Confirm the upgrade when prompted.

### Automatic Security Updates

Ubuntu's existing unattended-upgrades configuration was retained. No additional installation or configuration changes were required on this VM.

The existing `/etc/apt/apt.conf.d/20auto-upgrades` configuration is:

``` text
APT::Periodic::Update-Package-Lists "1";
APT::Periodic::Unattended-Upgrade "1";
```

Automatic security updates remain enabled. Automatic reboot was not enabled. Retain Ubuntu 24.04 LTS; do not run `do-release-upgrade` as part of this setup.

------------------------------------------------------------------------

## Step 1.17 --- Secure Production Server

### Configure UFW Firewall

Keep the current SSH session open while configuring the firewall. Use the same authorized public IP as the Azure network security group.

``` bash
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw allow from 50.39.205.227/32 to any port 22 proto tcp comment 'Authorized SSH access'
sudo ufw enable
```

Confirm firewall activation when prompted. If the authorized public IP changes, update both the Azure NSG and UFW rules.

### Configure SSH Security Hardening

Create a custom SSH configuration file:

``` bash
sudo nano /etc/ssh/sshd_config.d/10-mealcraft-hardening.conf
```

Enter the following contents:

``` text
# MealCraft Production Server
# Custom SSH Security Configuration

# Disable direct root login
PermitRootLogin no

# Require public key authentication
PubkeyAuthentication yes
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitEmptyPasswords no

# Limit authentication attempts and login time
MaxAuthTries 3
LoginGraceTime 60

# Disable unnecessary graphical forwarding
X11Forwarding no
```

Save with `Ctrl + O`, press `Enter`, and exit with `Ctrl + X`.

### Apply SSH Configuration

The syntax test below is retained as an essential safety prerequisite, not a general verification procedure. Do not reload if it reports an error.

``` bash
sudo sshd -t && sudo systemctl reload ssh.service
```

Keep the original session open until a new SSH connection succeeds. Azure Portal \> VM \> Operations \> Run command \> RunShellScript provides an alternative administrative recovery path while the Azure agent is operational.

### Restart Server

``` bash
sudo reboot
```

Reconnect using the SSH command in Step 1.13 after startup.

------------------------------------------------------------------------

## Step 1.18 --- Configure Persistent Swap

Create a 2 GiB swap file on the existing persistent OS disk. No additional Azure disk is required.

### Create Secure Swap File

Run only on a new setup where `/swapfile` does not already exist. Do not recreate or overwrite an active swap file.

``` bash
sudo install -o root -g root -m 600 /dev/null /swapfile
sudo dd if=/dev/zero of=/swapfile bs=1M count=2048 status=progress conv=fsync
```

The file is owned by root with permissions of 600 before allocating its contents.

### Initialize and Activate Swap

``` bash
sudo mkswap /swapfile
sudo swapon /swapfile
```

### Back Up Persistent Filesystem Configuration

Preserve the original configuration without overwriting an existing backup:

``` bash
sudo cp -a --update=none /etc/fstab /etc/fstab.pre-swap.bak
```

### Configure Automatic Swap Activation

``` bash
sudo nano /etc/fstab
```

Append the following lines. Preserve all existing filesystem entries and do not add a duplicate swap entry.

``` text
# MealCraft Production Server - Persistent Swap Configuration
/swapfile none swap sw 0 0
```

Save with `Ctrl + O`, press `Enter`, and exit with `Ctrl + X`.

### Reload Systemd Configuration

``` bash
sudo systemctl daemon-reload
```

Systemd automatically generates the swap unit from `/etc/fstab`. No custom startup service is required.

### Retain Default Memory Management Settings

No kernel parameter changes were made:

-   vm.swappiness = 60
-   vm.overcommit_memory = 0
-   vm.overcommit_ratio = 50

### Restart Server

``` bash
sudo reboot
```

Reconnect using the SSH command in Step 1.13. The swap file is configured to activate automatically at startup.

------------------------------------------------------------------------

## Setup Status

Steps 1.12--1.18 completed. This reference omits the separate verification procedures performed during setup. Azure billing and free-service eligibility still require follow-up; the VM is not confirmed cost-free. Production workload performance has not yet been measured.

Next step: Step 1.19 --- Install and Configure .NET 10 (not yet performed).
