#!/bin/sh
# Prepara un VPS Ubuntu 24.04 recién creado. Ejecutar UNA vez como root:
#   sh preparar-servidor.sh <usuario> "<llave pública SSH>"
# Crea un usuario con sudo y acceso solo por llave, desactiva root y contraseñas por SSH,
# activa firewall, fail2ban y actualizaciones de seguridad automáticas, e instala Docker.
set -eu

USUARIO="${1:?Falta el nombre del usuario}"
LLAVE="${2:?Falta la llave pública SSH}"

apt-get update
apt-get -y upgrade
apt-get -y install ca-certificates curl ufw fail2ban unattended-upgrades restic

# Usuario administrador con llave SSH
id "$USUARIO" >/dev/null 2>&1 || adduser --disabled-password --gecos "" "$USUARIO"
usermod -aG sudo "$USUARIO"
install -d -m 700 -o "$USUARIO" -g "$USUARIO" "/home/$USUARIO/.ssh"
echo "$LLAVE" > "/home/$USUARIO/.ssh/authorized_keys"
chown "$USUARIO:$USUARIO" "/home/$USUARIO/.ssh/authorized_keys"
chmod 600 "/home/$USUARIO/.ssh/authorized_keys"

# SSH: sin root y sin contraseñas
cat > /etc/ssh/sshd_config.d/10-endurecido.conf <<'EOF'
PermitRootLogin no
PasswordAuthentication no
KbdInteractiveAuthentication no
EOF
systemctl reload ssh

# Firewall: solo SSH y web
ufw default deny incoming
ufw default allow outgoing
ufw allow OpenSSH
ufw allow 80/tcp
ufw allow 443/tcp
ufw allow 443/udp
ufw --force enable

# Bloqueo de intentos de fuerza bruta por SSH y parches de seguridad automáticos
systemctl enable --now fail2ban
dpkg-reconfigure -f noninteractive unattended-upgrades

# Docker (repositorio oficial)
install -m 0755 -d /etc/apt/keyrings
curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
chmod a+r /etc/apt/keyrings/docker.asc
. /etc/os-release
echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu $VERSION_CODENAME stable" \
  > /etc/apt/sources.list.d/docker.list
apt-get update
apt-get -y install docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
usermod -aG docker "$USUARIO"

# Ojo: Docker publica puertos saltándose ufw. Por eso en docker-compose.yml solo Caddy publica
# puertos (80/443) y PostgreSQL no publica ninguno.

install -d -m 750 -o "$USUARIO" -g "$USUARIO" /opt/servidor
echo "Listo. Entra como $USUARIO (ssh $USUARIO@<ip>) y sigue infra/servidor/README.md."
